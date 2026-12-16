using FreshFruitMS.Domain.Common;
using FreshFruitMS.Domain.Enums;

namespace FreshFruitMS.Domain.Entities;

public class InventoryVoucher : BaseEntity
{
    public string VoucherCode { get; set; } = string.Empty;
    public InventoryTransactionType TransactionType { get; set; }
    public Guid? OrderId { get; set; }
    public Guid? SupplierId { get; set; }
    public InventoryVoucherStatus Status { get; set; } = InventoryVoucherStatus.Draft;
    public decimal TotalCostValue { get; set; }
    public string? ReasonNote { get; set; }
    public Guid CreatedBy { get; set; }
    public Guid? ApprovedBy { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Supplier? Supplier { get; set; }
    public Order? Order { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public User? ApprovedByUser { get; set; }
    public ICollection<InventoryVoucherItem> Items { get; set; } = new List<InventoryVoucherItem>();
}
