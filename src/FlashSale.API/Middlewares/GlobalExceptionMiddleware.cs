using System.Text.Json;
using FlashSale.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace FlashSale.API.Middlewares;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BusinessRuleException ex)
        {
            await WriteErrorResponseAsync(context, ex.StatusCode, ex.Message);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Terjadi konflik konkurensi stok saat checkout.");
            await WriteErrorResponseAsync(
                context,
                StatusCodes.Status409Conflict,
                "Stok produk baru saja berubah karena transaksi lain secara bersamaan. Silakan coba lagi."
            );
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("CK_FlashSaleItem_AvailableStock_NonNegative") == true)
        {
            await WriteErrorResponseAsync(context, StatusCodes.Status409Conflict, "Stok produk sudah habis.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception terjadi.");
            await WriteErrorResponseAsync(context, StatusCodes.Status500InternalServerError, "Terjadi kesalahan internal pada server.");
        }
    }

    private static async Task WriteErrorResponseAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(new
        {
            success = false,
            statusCode,
            message,
            timestamp = DateTime.UtcNow
        });

        await context.Response.WriteAsync(payload);
    }
}
