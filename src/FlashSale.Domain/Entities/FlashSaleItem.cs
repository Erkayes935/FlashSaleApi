using System.ComponentModel.DataAnnotations;

namespace FlashSale.Domain.Entities;

public class FlashSaleItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FlashSaleEventId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal OriginalPrice { get; set; }
    public decimal FlashSalePrice { get; set; }
    public int InitialStock { get; set; }
    public int AvailableStock { get; set; }
    public int MaxQtyPerUser { get; set; } = 1;

    public FlashSaleEvent? FlashSaleEvent { get; set; }
}
