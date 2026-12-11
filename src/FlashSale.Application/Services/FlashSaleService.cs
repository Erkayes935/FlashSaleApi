using FlashSale.Application.DTOs.FlashSale;
using FlashSale.Application.Interfaces;
using FlashSale.Application.Interfaces.Repositories;
using FlashSale.Application.Interfaces.Services;
using FlashSale.Domain.Entities;
using FlashSale.Domain.Exceptions;
using Microsoft.Extensions.Caching.Memory;

namespace FlashSale.Application.Services;

public class FlashSaleService : IFlashSaleService
{
    private const string ActiveEventsCacheKey = "active_flash_sales_cache";
    private readonly IFlashSaleRepository _flashSaleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemoryCache _cache;

    public FlashSaleService(IFlashSaleRepository flashSaleRepository, IUnitOfWork unitOfWork, IMemoryCache cache)
    {
        _flashSaleRepository = flashSaleRepository;
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task<FlashSaleEventResponse> CreateEventAsync(CreateFlashSaleRequest request, CancellationToken cancellationToken = default)
    {
        if (request.EndTime <= request.StartTime)
            throw new BusinessRuleException("EndTime harus lebih besar dari StartTime.");

        var flashSaleEvent = new FlashSaleEvent
        {
            Title = request.Title.Trim(),
            StartTime = DateTime.SpecifyKind(request.StartTime, DateTimeKind.Utc),
            EndTime = DateTime.SpecifyKind(request.EndTime, DateTimeKind.Utc),
            IsActive = true,
            Items = request.Items.Select(i =>
            {
                if (i.FlashSalePrice >= i.OriginalPrice)
                    throw new BusinessRuleException($"Harga flash sale '{i.ProductName}' harus lebih murah dari harga asli.");

                return new FlashSaleItem
                {
                    ProductName = i.ProductName.Trim(),
                    OriginalPrice = i.OriginalPrice,
                    FlashSalePrice = i.FlashSalePrice,
                    InitialStock = i.InitialStock,
                    AvailableStock = i.InitialStock,
                    MaxQtyPerUser = i.MaxQtyPerUser
                };
            }).ToList()
        };

        await _flashSaleRepository.AddAsync(flashSaleEvent, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        InvalidateActiveCache();

        return MapToResponse(flashSaleEvent);
    }

    public async Task<List<FlashSaleEventResponse>> GetActiveEventsAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(ActiveEventsCacheKey, out List<FlashSaleEventResponse>? cachedEvents) && cachedEvents is not null)
        {
            return cachedEvents;
        }

        var events = await _flashSaleRepository.GetActiveEventsAsync(DateTime.UtcNow, cancellationToken);
        var mapped = events.Select(MapToResponse).ToList();

        _cache.Set(ActiveEventsCacheKey, mapped, TimeSpan.FromSeconds(15));
        return mapped;
    }

    public async Task<FlashSaleEventResponse> GetEventByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ev = await _flashSaleRepository.GetByIdWithItemsAsync(id, cancellationToken)
            ?? throw new BusinessRuleException("Event flash sale tidak ditemukan.", 404);

        return MapToResponse(ev);
    }

    public async Task UpdateEventStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var ev = await _flashSaleRepository.GetByIdWithItemsAsync(id, cancellationToken)
            ?? throw new BusinessRuleException("Event flash sale tidak ditemukan.", 404);

        ev.IsActive = isActive;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        InvalidateActiveCache();
    }

    public void InvalidateActiveCache() => _cache.Remove(ActiveEventsCacheKey);

    private static FlashSaleEventResponse MapToResponse(FlashSaleEvent ev) =>
        new(
            ev.Id,
            ev.Title,
            ev.StartTime,
            ev.EndTime,
            ev.IsActive,
            ev.Items.Select(i => new FlashSaleItemResponse(
                i.Id,
                i.ProductName,
                i.OriginalPrice,
                i.FlashSalePrice,
                i.InitialStock,
                i.AvailableStock,
                i.MaxQtyPerUser
            )).ToList()
        );
}
