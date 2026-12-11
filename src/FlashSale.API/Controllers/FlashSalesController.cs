using FlashSale.Application.DTOs.FlashSale;
using FlashSale.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlashSale.API.Controllers;

[ApiController]
[Route("api/flash-sales")]
public class FlashSalesController : ControllerBase
{
    private readonly IFlashSaleService _flashSaleService;

    public FlashSalesController(IFlashSaleService flashSaleService) => _flashSaleService = flashSaleService;

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateEvent([FromBody] CreateFlashSaleRequest request, CancellationToken cancellationToken)
    {
        var result = await _flashSaleService.CreateEventAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetEventById), new { id = result.Id }, new { success = true, data = result });
    }

    [HttpGet("active")]
    [AllowAnonymous]
    public async Task<IActionResult> GetActiveEvents(CancellationToken cancellationToken)
    {
        var result = await _flashSaleService.GetActiveEventsAsync(cancellationToken);
        return Ok(new { success = true, data = result });
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetEventById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _flashSaleService.GetEventByIdAsync(id, cancellationToken);
        return Ok(new { success = true, data = result });
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromQuery] bool isActive, CancellationToken cancellationToken)
    {
        await _flashSaleService.UpdateEventStatusAsync(id, isActive, cancellationToken);
        return Ok(new { success = true, message = $"Status event berhasil diubah menjadi {(isActive ? "Aktif" : "Nonaktif")}." });
    }
}
