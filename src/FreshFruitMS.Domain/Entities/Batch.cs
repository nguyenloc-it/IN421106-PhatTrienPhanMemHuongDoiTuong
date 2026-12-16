using FreshFruitMS.Domain.Common;
using FreshFruitMS.Domain.Enums;

namespace FreshFruitMS.Domain.Entities;

public class Batch : BaseEntity
{
    public string BatchCode { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public DateOnly MfgDate { get; set; }
    public DateOnly ExpDate { get; set; }
    public decimal CostPrice { get; set; }
    public decimal InitialQty { get; set; }
    public decimal AvailableQty { get; set; }
    public decimal ReservedQty { get; set; }
    public BatchStatus Status { get; set; } = BatchStatus.Normal;
    public uint Version { get; set; }

    public Product Product { get; set; } = null!;
    public ICollection<InventoryVoucherItem> InventoryVoucherItems { get; set; } = new List<InventoryVoucherItem>();
    public ICollection<OrderBatchAllocation> OrderBatchAllocations { get; set; } = new List<OrderBatchAllocation>();
    public ICollection<ReturnRequestItem> ReturnRequestItems { get; set; } = new List<ReturnRequestItem>();
}
