using FlashSale.Application.Interfaces.Repositories;
using FlashSale.Domain.Entities;
using FlashSale.Domain.Enums;
using FlashSale.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FlashSale.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _context;

    public OrderRepository(AppDbContext context) => _context = context;

    public Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default)
        => _context.Orders
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.FlashSaleItem)
            .Include(o => o.PaymentTransaction)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken);

    public Task<List<Order>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.FlashSaleItem)
            .Include(o => o.PaymentTransaction)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<int> GetUserPurchasedQuantityForItemAsync(Guid userId, Guid flashSaleItemId, CancellationToken cancellationToken = default)
        => await _context.OrderItems
            .Where(oi => oi.FlashSaleItemId == flashSaleItemId
                      && oi.Order!.UserId == userId
                      && (oi.Order.Status == OrderStatus.PendingPayment
                          || oi.Order.Status == OrderStatus.Paid
                          || oi.Order.Status == OrderStatus.Fulfilled))
            .SumAsync(oi => oi.Quantity, cancellationToken);

    public Task<List<Order>> GetExpiredPendingOrdersAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
        => _context.Orders
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.FlashSaleItem)
            .Include(o => o.PaymentTransaction)
            .Where(o => o.Status == OrderStatus.PendingPayment && o.ExpiresAt <= nowUtc)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
        => await _context.Orders.AddAsync(order, cancellationToken);
}
