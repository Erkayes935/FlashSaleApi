using FlashSale.Application.Interfaces.Repositories;
using FlashSale.Domain.Entities;
using FlashSale.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace FlashSale.Infrastructure.Repositories;

public class FlashSaleRepository : IFlashSaleRepository
{
    private readonly AppDbContext _context;

    public FlashSaleRepository(AppDbContext context) => _context = context;

    public Task<List<FlashSaleEvent>> GetActiveEventsAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
        => _context.FlashSaleEvents
            .AsNoTracking()
            .Include(e => e.Items)
            .Where(e => e.IsActive && e.StartTime <= nowUtc && e.EndTime >= nowUtc)
            .OrderBy(e => e.EndTime)
            .ToListAsync(cancellationToken);

    public Task<FlashSaleEvent?> GetByIdWithItemsAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.FlashSaleEvents
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<List<FlashSaleItem>> GetItemsByIdsAsync(IEnumerable<Guid> itemIds, CancellationToken cancellationToken = default)
        => _context.FlashSaleItems
            .Include(i => i.FlashSaleEvent)
            .Where(i => itemIds.Contains(i.Id))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(FlashSaleEvent flashSaleEvent, CancellationToken cancellationToken = default)
        => await _context.FlashSaleEvents.AddAsync(flashSaleEvent, cancellationToken);
}
