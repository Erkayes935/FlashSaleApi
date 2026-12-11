using FlashSale.Application.DTOs.FlashSale;

namespace FlashSale.Application.Interfaces.Services;

public interface IFlashSaleService
{
    Task<FlashSaleEventResponse> CreateEventAsync(CreateFlashSaleRequest request, CancellationToken cancellationToken = default);
    Task<List<FlashSaleEventResponse>> GetActiveEventsAsync(CancellationToken cancellationToken = default);
    Task<FlashSaleEventResponse> GetEventByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task UpdateEventStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
    void InvalidateActiveCache();
}
