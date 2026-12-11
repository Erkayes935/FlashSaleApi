using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FlashSale.Application.DTOs.Payment;
using FlashSale.Application.Interfaces.Services;
using FlashSale.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FlashSale.Infrastructure.ExternalServices;

public class MidtransService : IMidtransService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<MidtransService> _logger;

    public MidtransService(HttpClient httpClient, IConfiguration configuration, ILogger<MidtransService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<MidtransSnapResponse> CreateSnapTransactionAsync(Order order, User user, CancellationToken cancellationToken = default)
    {
        var serverKey = _configuration["Midtrans:ServerKey"] ?? "SB-Mid-server-DUMMY";
        var useMockFallback = bool.TryParse(_configuration["Midtrans:EnableFallbackOnTimeout"], out var fallback) && fallback;

        var authBytes = Encoding.UTF8.GetBytes($"{serverKey}:");
        var base64Auth = Convert.ToBase64String(authBytes);

        var payload = new
        {
            transaction_details = new
            {
                order_id = order.OrderNumber,
                gross_amount = (long)order.TotalAmount
            },
            customer_details = new
            {
                first_name = user.FullName,
                email = user.Email
            },
            item_details = order.OrderItems.Select(oi => new
            {
                id = oi.FlashSaleItemId.ToString(),
                price = (long)oi.UnitPrice,
                quantity = oi.Quantity,
                name = oi.FlashSaleItem?.ProductName ?? "Flash Sale Item"
            }).ToList()
        };

        using var requestMessage = new HttpRequestMessage(HttpMethod.Post, "https://midtrans.com");
        requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Basic", base64Auth);
        requestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        requestMessage.Content = JsonContent.Create(payload);

        try
        {
            using var response = await _httpClient.SendAsync(requestMessage, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Midtrans Sandbox mengembalikan status {StatusCode}: {Body}", response.StatusCode, responseBody);
                if (useMockFallback)
                    return CreateSimulatedSnapResponse(order.OrderNumber);

                throw new HttpRequestException($"Gagal membuat transaksi Midtrans ({response.StatusCode}).");
            }

            using var jsonDoc = JsonDocument.Parse(responseBody);
            var token = jsonDoc.RootElement.GetProperty("token").GetString() ?? string.Empty;
            var redirectUrl = jsonDoc.RootElement.GetProperty("redirect_url").GetString() ?? string.Empty;

            return new MidtransSnapResponse(token, redirectUrl);
        }
        catch (Exception ex) when (useMockFallback && (ex is TaskCanceledException or HttpRequestException))
        {
            _logger.LogWarning(ex, "Midtrans Sandbox timeout/unreachable. Menggunakan fallback Snap Token lokal untuk order {OrderNumber}.", order.OrderNumber);
            return CreateSimulatedSnapResponse(order.OrderNumber);
        }
    }

    public bool VerifyWebhookSignature(string orderId, string statusCode, string grossAmount, string incomingSignature)
    {
        if (string.IsNullOrWhiteSpace(incomingSignature))
            return false;

        var serverKey = _configuration["Midtrans:ServerKey"] ?? string.Empty;
        var rawInput = $"{orderId}{statusCode}{grossAmount}{serverKey}";

        var hashBytes = SHA512.HashData(Encoding.UTF8.GetBytes(rawInput));
        var computedSignature = Convert.ToHexString(hashBytes).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedSignature),
            Encoding.UTF8.GetBytes(incomingSignature.ToLowerInvariant())
        );
    }

    private static MidtransSnapResponse CreateSimulatedSnapResponse(string orderNumber)
    {
        var mockToken = $"mock-snap-{Guid.NewGuid():N}";
        var mockUrl = $"https://midtrans.com{mockToken}?order_id={orderNumber}";
        return new MidtransSnapResponse(mockToken, mockUrl);
    }
}
