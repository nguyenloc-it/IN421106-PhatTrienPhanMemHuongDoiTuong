using FreshFruitMS.Domain.Common;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Domain.Exceptions;

namespace FreshFruitMS.Domain.Entities;

public class Order : BaseEntity
{
    public string OrderCode { get; set; } = string.Empty;
    public string? IdempotencyKey { get; set; }
    public string? RequestFingerprint { get; set; }
    public OrderChannel Channel { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal TotalAmount { get; set; }
    public decimal TotalCogs { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? DeliveryAddress { get; set; }
    public Guid? CreatedBy { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    public User? CreatedByUser { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<ReturnRequest> ReturnRequests { get; set; } = new List<ReturnRequest>();
    public ICollection<InventoryVoucher> InventoryVouchers { get; set; } = new List<InventoryVoucher>();

    public void TransitionTo(OrderStatus nextStatus)
    {
        var isAllowed = (Status, nextStatus) is
            (OrderStatus.Pending, OrderStatus.Confirmed) or
            (OrderStatus.Confirmed, OrderStatus.Packing) or
            (OrderStatus.Packing, OrderStatus.Shipping) or
            (OrderStatus.Shipping, OrderStatus.Completed) or
            (OrderStatus.Shipping, OrderStatus.ReturnRequested) or
            (OrderStatus.Completed, OrderStatus.ReturnRequested) or
            (OrderStatus.ReturnRequested, OrderStatus.Returned) or
            (OrderStatus.Returned, OrderStatus.ReturnRequested);

        if (!isAllowed)
        {
            throw new BusinessRuleException($"Order cannot transition from {Status} to {nextStatus}.");
        }

        Status = nextStatus;
        if (nextStatus == OrderStatus.Completed)
        {
            CompletedAt = DateTime.UtcNow;
        }
    }

    public void Cancel(string reason)
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Packing))
        {
            throw new BusinessRuleException($"An order in {Status} status cannot be cancelled.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new BusinessRuleException("A cancellation reason is required.");
        }

        CancelReason = reason.Trim();
        Status = OrderStatus.Cancelled;
    }
}
