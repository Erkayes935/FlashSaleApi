using System.ComponentModel.DataAnnotations;

namespace FlashSale.Application.DTOs.FlashSale;

public record CreateFlashSaleItemRequest(
    [Required] string ProductName,
    [Range(1, double.MaxValue)] decimal OriginalPrice,
    [Range(1, double.MaxValue)] decimal FlashSalePrice,
    [Range(1, int.MaxValue)] int InitialStock,
    [Range(1, 100)] int MaxQtyPerUser = 1
);

public record CreateFlashSaleRequest(
    [Required] string Title,
    [Required] DateTime StartTime,
    [Required] DateTime EndTime,
    [Required, MinLength(1)] List<CreateFlashSaleItemRequest> Items
);

public record FlashSaleItemResponse(
    Guid Id,
    string ProductName,
    decimal OriginalPrice,
    decimal FlashSalePrice,
    int InitialStock,
    int AvailableStock,
    int MaxQtyPerUser
);

public record FlashSaleEventResponse(
    Guid Id,
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    bool IsActive,
    List<FlashSaleItemResponse> Items
);
