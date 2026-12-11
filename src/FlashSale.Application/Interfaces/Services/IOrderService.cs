using FlashSale.Application.DTOs.Order;
using FlashSale.Application.DTOs.Payment;

namespace FlashSale.Application.Interfaces.Services;

public interface IOrderService
{
    Task<OrderResponse> CheckoutAsync(Guid userId, CheckoutRequest request, CancellationToken cancellationToken = default);
    Task<List<OrderResponse>> GetMyOrdersAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<OrderResponse> GetOrderByNumberAsync(string orderNumber, Guid requesterId, bool isAdmin, CancellationToken cancellationToken = default);
    Task FulfillOrderAsync(string orderNumber, CancellationToken cancellationToken = default);
    Task HandleMidtransWebhookAsync(MidtransWebhookPayload payload, string rawPayload, CancellationToken cancellationToken = default);
}
