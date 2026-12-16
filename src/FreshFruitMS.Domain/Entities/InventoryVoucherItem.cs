using FreshFruitMS.Domain.Common;

namespace FreshFruitMS.Domain.Entities;

public class InventoryVoucherItem : BaseEntity
{
    public Guid InventoryVoucherId { get; set; }
    public Guid ProductId { get; set; }
    public Guid BatchId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    public decimal? StockDelta { get; set; }

    public InventoryVoucher InventoryVoucher { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public Batch Batch { get; set; } = null!;
}
