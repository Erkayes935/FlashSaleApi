using System.ComponentModel.DataAnnotations;

namespace FlashSale.Application.DTOs.Order;

public record CheckoutItemRequest(
    [Required] Guid FlashSaleItemId,
    [Range(1, 100)] int Quantity
);

public record CheckoutRequest(
    [Required, MinLength(1)] List<CheckoutItemRequest> Items
);

public record OrderItemResponse(
    Guid FlashSaleItemId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal
);

public record OrderResponse(
    Guid Id,
    string OrderNumber,
    decimal TotalAmount,
    string Status,
    DateTime ExpiresAt,
    DateTime CreatedAt,
    string? SnapToken,
    string? RedirectUrl,
    List<OrderItemResponse> Items
);
