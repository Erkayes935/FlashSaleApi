using System.Text.Json;
using FlashSale.Application.DTOs.Payment;
using FlashSale.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlashSale.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WebhooksController : ControllerBase
{
    private readonly IOrderService _orderService;

    public WebhooksController(IOrderService orderService) => _orderService = orderService;

    [HttpPost("midtrans")]
    [AllowAnonymous]
    public async Task<IActionResult> MidtransNotification([FromBody] MidtransWebhookPayload payload, CancellationToken cancellationToken)
    {
        var rawPayload = JsonSerializer.Serialize(payload);
        await _orderService.HandleMidtransWebhookAsync(payload, rawPayload, cancellationToken);
        return Ok(new { success = true, message = "Webhook processed." });
    }
}
