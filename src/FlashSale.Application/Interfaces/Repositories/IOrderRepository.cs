using FlashSale.Domain.Entities;

namespace FlashSale.Application.Interfaces.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default);
    Task<List<Order>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<int> GetUserPurchasedQuantityForItemAsync(Guid userId, Guid flashSaleItemId, CancellationToken cancellationToken = default);
    Task<List<Order>> GetExpiredPendingOrdersAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}
