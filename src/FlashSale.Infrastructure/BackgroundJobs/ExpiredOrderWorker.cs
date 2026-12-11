using FlashSale.Application.Interfaces;
using FlashSale.Application.Interfaces.Repositories;
using FlashSale.Application.Interfaces.Services;
using FlashSale.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FlashSale.Infrastructure.BackgroundJobs;

public class ExpiredOrderWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpiredOrderWorker> _logger;

    public ExpiredOrderWorker(IServiceScopeFactory scopeFactory, ILogger<ExpiredOrderWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ExpiredOrderWorker mulai berjalan.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredOrdersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Terjadi kesalahan saat memproses expired orders.");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task ProcessExpiredOrdersAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var orderRepository = scope.ServiceProvider.GetRequiredService<IOrderRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var flashSaleService = scope.ServiceProvider.GetRequiredService<IFlashSaleService>();

        var expiredOrders = await orderRepository.GetExpiredPendingOrdersAsync(DateTime.UtcNow, cancellationToken);
        if (expiredOrders.Count == 0)
            return;

        foreach (var order in expiredOrders)
        {
            order.Status = OrderStatus.Expired;

            if (order.PaymentTransaction is not null)
            {
                order.PaymentTransaction.TransactionStatus = PaymentStatus.Expire;
                order.PaymentTransaction.UpdatedAt = DateTime.UtcNow;
            }

            foreach (var orderItem in order.OrderItems)
            {
                if (orderItem.FlashSaleItem is not null)
                    orderItem.FlashSaleItem.AvailableStock += orderItem.Quantity;
            }

            _logger.LogInformation("Order {OrderNumber} kedaluwarsa. Stok item dikembalikan.", order.OrderNumber);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        flashSaleService.InvalidateActiveCache();
    }
}
