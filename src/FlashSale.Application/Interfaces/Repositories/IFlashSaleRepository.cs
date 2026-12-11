using FlashSale.Domain.Entities;

namespace FlashSale.Application.Interfaces.Repositories;

public interface IFlashSaleRepository
{
    Task<List<FlashSaleEvent>> GetActiveEventsAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<FlashSaleEvent?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<FlashSaleItem>> GetItemsByIdsAsync(IEnumerable<Guid> itemIds, CancellationToken cancellationToken = default);
    Task AddAsync(FlashSaleEvent flashSaleEvent, CancellationToken cancellationToken = default);
}
