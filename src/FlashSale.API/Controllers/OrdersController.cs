using System.Security.Claims;
using FlashSale.Application.DTOs.Order;
using FlashSale.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlashSale.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService) => _orderService = orderService;

    [HttpPost("checkout")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _orderService.CheckoutAsync(userId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new { success = true, data = result });
    }

    [HttpGet("my-orders")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyOrders(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _orderService.GetMyOrdersAsync(userId, cancellationToken);
        return Ok(new { success = true, data = result });
    }

    [HttpGet("{orderNumber}")]
    public async Task<IActionResult> GetOrderByNumber(string orderNumber, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var result = await _orderService.GetOrderByNumberAsync(orderNumber, userId, isAdmin, cancellationToken);
        return Ok(new { success = true, data = result });
    }

    [HttpPatch("{orderNumber}/fulfill")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> FulfillOrder(string orderNumber, CancellationToken cancellationToken)
    {
        await _orderService.FulfillOrderAsync(orderNumber, cancellationToken);
        return Ok(new { success = true, message = $"Order {orderNumber} berhasil diproses (Fulfilled)." });
    }

    private Guid GetCurrentUserId()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID tidak ditemukan di token.");
        return Guid.Parse(idClaim);
    }
}
