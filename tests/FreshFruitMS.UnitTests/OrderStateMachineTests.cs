using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Domain.Exceptions;

namespace FreshFruitMS.UnitTests;

public sealed class OrderStateMachineTests
{
    [Fact]
    public void Online_order_follows_validated_lifecycle()
    {
        var order = new Order { Channel = OrderChannel.Online };

        order.TransitionTo(OrderStatus.Confirmed);
        order.TransitionTo(OrderStatus.Packing);
        order.TransitionTo(OrderStatus.Shipping);
        order.TransitionTo(OrderStatus.Completed);

        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.NotNull(order.CompletedAt);
    }

    [Fact]
    public void Order_cannot_skip_a_lifecycle_state()
    {
        var order = new Order { Channel = OrderChannel.Online };

        Assert.Throws<BusinessRuleException>(() => order.TransitionTo(OrderStatus.Shipping));
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public void Only_unshipped_orders_can_be_cancelled()
    {
        var order = new Order { Status = OrderStatus.Packing };
        order.Cancel("Customer requested cancellation");

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal("Customer requested cancellation", order.CancelReason);

        var shippedOrder = new Order { Status = OrderStatus.Shipping };
        Assert.Throws<BusinessRuleException>(() => shippedOrder.Cancel("Too late"));
    }

    [Fact]
    public void Returned_order_can_request_an_additional_partial_return()
    {
        var order = new Order { Status = OrderStatus.Completed };

        order.TransitionTo(OrderStatus.ReturnRequested);
        order.TransitionTo(OrderStatus.Returned);
        order.TransitionTo(OrderStatus.ReturnRequested);

        Assert.Equal(OrderStatus.ReturnRequested, order.Status);
    }
}
