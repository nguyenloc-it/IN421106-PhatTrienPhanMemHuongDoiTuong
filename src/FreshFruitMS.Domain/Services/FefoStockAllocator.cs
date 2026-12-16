using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Domain.Exceptions;

namespace FreshFruitMS.Domain.Services;

public sealed record BatchAllocationPlan(Batch Batch, decimal Quantity, decimal UnitCostSnapshot);

public static class FefoStockAllocator
{
    public static IReadOnlyList<BatchAllocationPlan> Plan(
        IEnumerable<Batch> batches,
        decimal requestedQuantity,
        DateOnly today)
    {
        if (requestedQuantity <= 0)
        {
            throw new BusinessRuleException("The requested stock quantity must be greater than zero.");
        }

        var eligibleBatches = batches
            .Where(batch =>
                batch.Status != BatchStatus.Expired &&
                batch.ExpDate >= today &&
                batch.AvailableQty > 0)
            .OrderBy(batch => batch.ExpDate)
            .ThenBy(batch => batch.BatchCode, StringComparer.Ordinal)
            .ThenBy(batch => batch.Id)
            .ToArray();

        if (eligibleBatches.Sum(batch => batch.AvailableQty) < requestedQuantity)
        {
            throw new BusinessRuleException(
                "Insufficient non-expired stock; available stock was not changed.");
        }

        var remaining = requestedQuantity;
        var allocations = new List<BatchAllocationPlan>();
        foreach (var batch in eligibleBatches)
        {
            var quantity = Math.Min(remaining, batch.AvailableQty);
            allocations.Add(new BatchAllocationPlan(batch, quantity, batch.CostPrice));
            remaining -= quantity;

            if (remaining == 0)
            {
                break;
            }
        }

        return allocations;
    }
}
