using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Domain.Exceptions;
using FreshFruitMS.Domain.Services;

namespace FreshFruitMS.UnitTests;

public sealed class FefoStockAllocatorTests
{
    [Fact]
    public void Plan_allocates_across_batches_in_expiry_order_and_skips_expired_batches()
    {
        var today = new DateOnly(2026, 12, 16);
        var later = new Batch
        {
            BatchCode = "LOT-LATER",
            ExpDate = today.AddDays(20),
            AvailableQty = 5,
            CostPrice = 10
        };
        var sooner = new Batch
        {
            BatchCode = "LOT-SOONER",
            ExpDate = today.AddDays(10),
            AvailableQty = 3,
            CostPrice = 20
        };
        var expiredByDate = new Batch
        {
            BatchCode = "LOT-PAST-DATE",
            ExpDate = today.AddDays(-1),
            AvailableQty = 10
        };
        var markedExpired = new Batch
        {
            BatchCode = "LOT-EXPIRED-STATUS",
            ExpDate = today.AddDays(5),
            AvailableQty = 10,
            Status = BatchStatus.Expired
        };

        var plan = FefoStockAllocator.Plan(
            [later, expiredByDate, markedExpired, sooner],
            6,
            today);

        Assert.Collection(
            plan,
            allocation =>
            {
                Assert.Same(sooner, allocation.Batch);
                Assert.Equal(3, allocation.Quantity);
                Assert.Equal(20, allocation.UnitCostSnapshot);
            },
            allocation =>
            {
                Assert.Same(later, allocation.Batch);
                Assert.Equal(3, allocation.Quantity);
            });
        Assert.Equal(5, later.AvailableQty);
        Assert.Equal(3, sooner.AvailableQty);
    }

    [Fact]
    public void Plan_rejects_insufficient_non_expired_stock_without_mutating_batches()
    {
        var today = new DateOnly(2026, 12, 16);
        var batch = new Batch
        {
            BatchCode = "LOT-ONLY",
            ExpDate = today.AddDays(1),
            AvailableQty = 2
        };

        var exception = Assert.Throws<BusinessRuleException>(() =>
            FefoStockAllocator.Plan([batch], 3, today));

        Assert.Contains("Insufficient", exception.Message);
        Assert.Equal(2, batch.AvailableQty);
    }

    [Fact]
    public void Plan_rejects_non_positive_requested_quantity()
    {
        Assert.Throws<BusinessRuleException>(() =>
            FefoStockAllocator.Plan([], 0, new DateOnly(2026, 12, 16)));
    }
}
