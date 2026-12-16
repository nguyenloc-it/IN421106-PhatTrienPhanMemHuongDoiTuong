using FreshFruitMS.Domain.Common;
using FreshFruitMS.Domain.Enums;

namespace FreshFruitMS.Domain.Entities;

public class ReturnRequestItem : BaseEntity
{
    public Guid ReturnRequestId { get; set; }
    public Guid OrderItemId { get; set; }
    public Guid BatchId { get; set; }
    public decimal Quantity { get; set; }
    public ReturnItemCondition Condition { get; set; }
    public string? Note { get; set; }

    public ReturnRequest ReturnRequest { get; set; } = null!;
    public OrderItem OrderItem { get; set; } = null!;
    public Batch Batch { get; set; } = null!;
}
