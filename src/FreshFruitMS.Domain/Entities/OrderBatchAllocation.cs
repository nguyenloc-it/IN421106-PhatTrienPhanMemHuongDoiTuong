using FreshFruitMS.Domain.Common;

namespace FreshFruitMS.Domain.Entities;

public class OrderBatchAllocation : BaseEntity
{
    public Guid OrderItemId { get; set; }
    public Guid BatchId { get; set; }
    public decimal AllocatedQty { get; set; }
    public decimal UnitCostSnapshot { get; set; }

    public OrderItem OrderItem { get; set; } = null!;
    public Batch Batch { get; set; } = null!;
}
