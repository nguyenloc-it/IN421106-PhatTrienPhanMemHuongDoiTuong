using FreshFruitMS.Domain.Common;
using FreshFruitMS.Domain.Enums;

namespace FreshFruitMS.Domain.Entities;

public class Product : BaseEntity
{
    public string SkuCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public UnitOfMeasure UnitOfMeasure { get; set; }
    public decimal RetailPrice { get; set; }
    public decimal? WholesalePrice { get; set; }
    public decimal? PromoPrice { get; set; }
    public decimal MinStock { get; set; }
    public bool IsActive { get; set; } = true;
    public uint Version { get; set; }

    public Category Category { get; set; } = null!;
    public ICollection<Batch> Batches { get; set; } = new List<Batch>();
    public ICollection<InventoryVoucherItem> InventoryVoucherItems { get; set; } = new List<InventoryVoucherItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
