using FlashSale.Domain.Enums;

namespace FlashSale.Domain.Entities;

public class PaymentTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public string? MidtransTransactionId { get; set; }
    public string? SnapToken { get; set; }
    public string? RedirectUrl { get; set; }
    public string? PaymentType { get; set; }
    public decimal GrossAmount { get; set; }
    public PaymentStatus TransactionStatus { get; set; } = PaymentStatus.Pending;
    public string? SignatureKey { get; set; }
    public string? RawWebhookPayload { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Order? Order { get; set; }
}
