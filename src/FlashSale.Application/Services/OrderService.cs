using FlashSale.Application.DTOs.Order;
using FlashSale.Application.DTOs.Payment;
using FlashSale.Application.Interfaces;
using FlashSale.Application.Interfaces.Repositories;
using FlashSale.Application.Interfaces.Services;
using FlashSale.Domain.Entities;
using FlashSale.Domain.Enums;
using FlashSale.Domain.Exceptions;

namespace FlashSale.Application.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IFlashSaleRepository _flashSaleRepository;
    private readonly IUserRepository _userRepository;
    private readonly IMidtransService _midtransService;
    private readonly IFlashSaleService _flashSaleService;
    private readonly IUnitOfWork _unitOfWork;

    public OrderService(
        IOrderRepository orderRepository,
        IFlashSaleRepository flashSaleRepository,
        IUserRepository userRepository,
        IMidtransService midtransService,
        IFlashSaleService flashSaleService,
        IUnitOfWork unitOfWork)
    {
        _orderRepository = orderRepository;
        _flashSaleRepository = flashSaleRepository;
        _userRepository = userRepository;
        _midtransService = midtransService;
        _flashSaleService = flashSaleService;
        _unitOfWork = unitOfWork;
    }

    public async Task<OrderResponse> CheckoutAsync(Guid userId, CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new BusinessRuleException("User tidak ditemukan.", 404);

        var groupedItems = request.Items
            .GroupBy(x => x.FlashSaleItemId)
            .Select(g => new { ItemId = g.Key, TotalQty = g.Sum(x => x.Quantity) })
            .ToList();

        var itemIds = groupedItems.Select(x => x.ItemId).ToList();
        var dbItems = await _flashSaleRepository.GetItemsByIdsAsync(itemIds, cancellationToken);

        if (dbItems.Count != itemIds.Count)
            throw new BusinessRuleException("Satu atau lebih item flash sale tidak ditemukan.", 404);

        var now = DateTime.UtcNow;
        var orderItems = new List<OrderItem>();
        decimal totalAmount = 0;

        foreach (var reqItem in groupedItems)
        {
            var item = dbItems.First(x => x.Id == reqItem.ItemId);
            var ev = item.FlashSaleEvent!;

            if (!ev.IsActive || now < ev.StartTime || now > ev.EndTime)
                throw new BusinessRuleException($"Event flash sale untuk '{item.ProductName}' sedang tidak berlangsung.");

            if (item.AvailableStock < reqItem.TotalQty)
                throw new BusinessRuleException($"Stok '{item.ProductName}' tidak mencukupi (tersisa {item.AvailableStock}).", 409);

            var previouslyBought = await _orderRepository.GetUserPurchasedQuantityForItemAsync(userId, item.Id, cancellationToken);
            if (previouslyBought + reqItem.TotalQty > item.MaxQtyPerUser)
                throw new BusinessRuleException($"Batas pembelian maksimal untuk '{item.ProductName}' adalah {item.MaxQtyPerUser} unit per akun.");

            // Kurangi stok (akan divalidasi oleh RowVersion/xmin saat SaveChangesAsync)
            item.AvailableStock -= reqItem.TotalQty;

            var subtotal = item.FlashSalePrice * reqItem.TotalQty;
            totalAmount += subtotal;

            orderItems.Add(new OrderItem
            {
                FlashSaleItemId = item.Id,
                Quantity = reqItem.TotalQty,
                UnitPrice = item.FlashSalePrice,
                FlashSaleItem = item
            });
        }

                var orderNumber = $"FS-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
        var order = new Order
        {
            OrderNumber = orderNumber,
            UserId = userId,
            TotalAmount = totalAmount,
            Status = OrderStatus.PendingPayment,
            ExpiresAt = now.AddMinutes(15),
            OrderItems = orderItems
        };

        var snapResult = await _midtransService.CreateSnapTransactionAsync(order, user, cancellationToken);

        order.PaymentTransaction = new PaymentTransaction
        {
            OrderId = order.Id,
            SnapToken = snapResult.Token,
            RedirectUrl = snapResult.RedirectUrl,
            GrossAmount = totalAmount,
            TransactionStatus = PaymentStatus.Pending
        };

        await _orderRepository.AddAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _flashSaleService.InvalidateActiveCache();

        return MapToResponse(order);
    }

    public async Task<List<OrderResponse>> GetMyOrdersAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var orders = await _orderRepository.GetByUserIdAsync(userId, cancellationToken);
        return orders.Select(MapToResponse).ToList();
    }

    public async Task<OrderResponse> GetOrderByNumberAsync(string orderNumber, Guid requesterId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByOrderNumberAsync(orderNumber, cancellationToken)
            ?? throw new BusinessRuleException("Order tidak ditemukan.", 404);

        if (!isAdmin && order.UserId != requesterId)
            throw new BusinessRuleException("Anda tidak memiliki akses ke order ini.", 403);

        return MapToResponse(order);
    }

    public async Task FulfillOrderAsync(string orderNumber, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByOrderNumberAsync(orderNumber, cancellationToken)
            ?? throw new BusinessRuleException("Order tidak ditemukan.", 404);

        if (order.Status != OrderStatus.Paid)
            throw new BusinessRuleException("Hanya order dengan status Paid yang dapat diproses (Fulfill).");

        order.Status = OrderStatus.Fulfilled;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task HandleMidtransWebhookAsync(MidtransWebhookPayload payload, string rawPayload, CancellationToken cancellationToken = default)
    {
        // 1. Verifikasi SHA-512 Signature
        var isValid = _midtransService.VerifyWebhookSignature(
            payload.OrderId,
            payload.StatusCode,
            payload.GrossAmount,
            payload.SignatureKey);

        if (!isValid)
            throw new BusinessRuleException("Invalid Midtrans SHA-512 signature.", 401);

        // 2. Cari Order & PaymentTransaction
        var order = await _orderRepository.GetByOrderNumberAsync(payload.OrderId, cancellationToken)
            ?? throw new BusinessRuleException($"Order '{payload.OrderId}' tidak ditemukan.", 404);

        var payment = order.PaymentTransaction
            ?? throw new BusinessRuleException("Data transaksi pembayaran tidak ditemukan.", 404);

        // 3. Idempotency check: abaikan jika status transaksi sudah final
        if (payment.TransactionStatus is PaymentStatus.Settlement or PaymentStatus.Expire or PaymentStatus.Cancel or PaymentStatus.Deny)
            return;

        payment.MidtransTransactionId = payload.TransactionId;
        payment.PaymentType = payload.PaymentType;
        payment.SignatureKey = payload.SignatureKey;
        payment.RawWebhookPayload = rawPayload;
        payment.UpdatedAt = DateTime.UtcNow;

        var status = payload.TransactionStatus.ToLowerInvariant();
        if (status == "settlement" || (status == "capture" && payload.FraudStatus?.ToLowerInvariant() == "accept"))
        {
            payment.TransactionStatus = PaymentStatus.Settlement;
            order.Status = OrderStatus.Paid;
        }
        else if (status is "expire" or "cancel" or "deny")
        {
            payment.TransactionStatus = status switch
            {
                "expire" => PaymentStatus.Expire,
                "cancel" => PaymentStatus.Cancel,
                _ => PaymentStatus.Deny
            };

            order.Status = status == "expire" ? OrderStatus.Expired : OrderStatus.Cancelled;

            // Kembalikan stok item flash sale
            foreach (var orderItem in order.OrderItems)
            {
                if (orderItem.FlashSaleItem is not null)
                    orderItem.FlashSaleItem.AvailableStock += orderItem.Quantity;
            }

            _flashSaleService.InvalidateActiveCache();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static OrderResponse MapToResponse(Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.TotalAmount,
            order.Status.ToString(),
            order.ExpiresAt,
            order.CreatedAt,
            order.PaymentTransaction?.SnapToken,
            order.PaymentTransaction?.RedirectUrl,
            order.OrderItems.Select(oi => new OrderItemResponse(
                oi.FlashSaleItemId,
                oi.FlashSaleItem?.ProductName ?? "Product",
                oi.Quantity,
                oi.UnitPrice,
                oi.UnitPrice * oi.Quantity
            )).ToList()
        );
}
