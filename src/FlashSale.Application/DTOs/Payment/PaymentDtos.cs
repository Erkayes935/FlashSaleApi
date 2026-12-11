using System.Text.Json.Serialization;

namespace FlashSale.Application.DTOs.Payment;

public record MidtransSnapResponse(
    string Token,
    string RedirectUrl
);

public class MidtransWebhookPayload
{
    [JsonPropertyName("transaction_id")]
    public string? TransactionId { get; set; }

    [JsonPropertyName("order_id")]
    public string OrderId { get; set; } = string.Empty;

    [JsonPropertyName("gross_amount")]
    public string GrossAmount { get; set; } = string.Empty;

    [JsonPropertyName("payment_type")]
    public string? PaymentType { get; set; }

    [JsonPropertyName("transaction_status")]
    public string TransactionStatus { get; set; } = string.Empty;

    [JsonPropertyName("fraud_status")]
    public string? FraudStatus { get; set; }

    [JsonPropertyName("status_code")]
    public string StatusCode { get; set; } = string.Empty;

    [JsonPropertyName("signature_key")]
    public string SignatureKey { get; set; } = string.Empty;
}
