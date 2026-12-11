using System.Security.Cryptography;
using System.Text;
using FlashSale.Application.DTOs.Order;
using FlashSale.Application.DTOs.Payment;
using FlashSale.Application.Interfaces;
using FlashSale.Application.Interfaces.Repositories;
using FlashSale.Application.Interfaces.Services;
using FlashSale.Application.Services;
using FlashSale.Domain.Entities;
using FlashSale.Domain.Enums;
using FlashSale.Domain.Exceptions;
using FlashSale.Infrastructure.ExternalServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FlashSale.Tests;

public class OrderAndPaymentTests
{
    private const string TestServerKey = "SB-Mid-server-TEST_UNIT_KEY_12345";

    [Fact]
    public void VerifyWebhookSignature_ShouldReturnTrue_WhenSha512Matches()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Midtrans:ServerKey"] = TestServerKey })
            .Build();

        var service = new MidtransService(new HttpClient(), config, NullLogger<MidtransService>.Instance);

        var orderId = "FS-20261212-ABC123";
        var statusCode = "200";
        var grossAmount = "599000.00";
        var raw = $"{orderId}{statusCode}{grossAmount}{TestServerKey}";
        var validSignature = Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();

        Assert.True(service.VerifyWebhookSignature(orderId, statusCode, grossAmount, validSignature));
        Assert.False(service.VerifyWebhookSignature(orderId, statusCode, grossAmount, "tampered_invalid_signature"));
    }

    [Fact]
    public async Task CheckoutAsync_ShouldDeductStockAndCreateOrder_WhenValid()
    {
        var userId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var user = new User { Id = userId, FullName = "Customer Test", Email = "cust@test.com" };
        var flashItem = new FlashSaleItem
        {
            Id = itemId,
            ProductName = "Mechanical Keyboard",
            OriginalPrice = 1000000,
            FlashSalePrice = 500000,
            InitialStock = 5,
            AvailableStock = 5,
            MaxQtyPerUser = 2,
            FlashSaleEvent = new FlashSaleEvent
            {
                IsActive = true,
                StartTime = DateTime.UtcNow.AddHours(-1),
                EndTime = DateTime.UtcNow.AddHours(1)
            }
        };

        var orderRepo = new Mock<IOrderRepository>();
        var flashRepo = new Mock<IFlashSaleRepository>();
        var userRepo = new Mock<IUserRepository>();
        var midtrans = new Mock<IMidtransService>();
        var flashService = new Mock<IFlashSaleService>();
        var uow = new Mock<IUnitOfWork>();

        userRepo.Setup(r => r.GetByIdAsync(userId, default)).ReturnsAsync(user);
        flashRepo.Setup(r => r.GetItemsByIdsAsync(It.IsAny<IEnumerable<Guid>>(), default)).ReturnsAsync([flashItem]);
        orderRepo.Setup(r => r.GetUserPurchasedQuantityForItemAsync(userId, itemId, default)).ReturnsAsync(0);
        midtrans.Setup(m => m.CreateSnapTransactionAsync(It.IsAny<Order>(), user, default))
                .ReturnsAsync(new MidtransSnapResponse("snap-token-123", "https://midtrans.com"));

        var sut = new OrderService(orderRepo.Object, flashRepo.Object, userRepo.Object, midtrans.Object, flashService.Object, uow.Object);
        var result = await sut.CheckoutAsync(userId, new CheckoutRequest([new CheckoutItemRequest(itemId, 2)]));

        Assert.Equal(3, flashItem.AvailableStock);
        Assert.Equal(1000000, result.TotalAmount);
        Assert.Equal("snap-token-123", result.SnapToken);
    }

    [Fact]
    public async Task CheckoutAsync_ShouldThrow409_WhenStockIsInsufficient()
    {
        var userId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var user = new User { Id = userId, FullName = "Customer Test", Email = "cust@test.com" };
        var flashItem = new FlashSaleItem
        {
            Id = itemId,
            ProductName = "Limited GPU",
            AvailableStock = 1,
            MaxQtyPerUser = 2,
            FlashSaleEvent = new FlashSaleEvent { IsActive = true, StartTime = DateTime.UtcNow.AddHours(-1), EndTime = DateTime.UtcNow.AddHours(1) }
        };

        var userRepo = new Mock<IUserRepository>();
        var flashRepo = new Mock<IFlashSaleRepository>();
        userRepo.Setup(r => r.GetByIdAsync(userId, default)).ReturnsAsync(user);
        flashRepo.Setup(r => r.GetItemsByIdsAsync(It.IsAny<IEnumerable<Guid>>(), default)).ReturnsAsync([flashItem]);

        var sut = new OrderService(Mock.Of<IOrderRepository>(), flashRepo.Object, userRepo.Object, Mock.Of<IMidtransService>(), Mock.Of<IFlashSaleService>(), Mock.Of<IUnitOfWork>());

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            sut.CheckoutAsync(userId, new CheckoutRequest([new CheckoutItemRequest(itemId, 2)])));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task HandleMidtransWebhookAsync_ShouldRestoreStock_WhenTransactionExpires()
    {
        var flashItem = new FlashSaleItem { Id = Guid.NewGuid(), AvailableStock = 4 };
        var order = new Order
        {
            OrderNumber = "FS-20261212-EXP001",
            Status = OrderStatus.PendingPayment,
            OrderItems = [new OrderItem { FlashSaleItem = flashItem, Quantity = 1 }],
            PaymentTransaction = new PaymentTransaction { TransactionStatus = PaymentStatus.Pending }
        };

        var orderRepo = new Mock<IOrderRepository>();
        var midtrans = new Mock<IMidtransService>();
        orderRepo.Setup(r => r.GetByOrderNumberAsync(order.OrderNumber, default)).ReturnsAsync(order);
        midtrans.Setup(m => m.VerifyWebhookSignature(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(true);

        var sut = new OrderService(orderRepo.Object, Mock.Of<IFlashSaleRepository>(), Mock.Of<IUserRepository>(), midtrans.Object, Mock.Of<IFlashSaleService>(), Mock.Of<IUnitOfWork>());

        await sut.HandleMidtransWebhookAsync(new MidtransWebhookPayload
        {
            OrderId = order.OrderNumber,
            StatusCode = "202",
            GrossAmount = "500000.00",
            TransactionStatus = "expire",
            SignatureKey = "valid_sig"
        }, "{}");

        Assert.Equal(OrderStatus.Expired, order.Status);
        Assert.Equal(5, flashItem.AvailableStock);
    }
}
