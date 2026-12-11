using FlashSale.Application.DTOs.Payment;
using FlashSale.Domain.Entities;

namespace FlashSale.Application.Interfaces.Services;

public interface IMidtransService
{
    Task<MidtransSnapResponse> CreateSnapTransactionAsync(Order order, User user, CancellationToken cancellationToken = default);
    bool VerifyWebhookSignature(string orderId, string statusCode, string grossAmount, string incomingSignature);
}
