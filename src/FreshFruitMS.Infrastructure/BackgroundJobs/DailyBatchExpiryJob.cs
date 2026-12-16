using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Quartz;

namespace FreshFruitMS.Infrastructure.BackgroundJobs;

[DisallowConcurrentExecution]
public sealed class DailyBatchExpiryJob(
    AppDbContext dbContext,
    ILogger<DailyBatchExpiryJob> logger) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var nearExpiryThreshold = today.AddDays(3);
        logger.LogInformation("Starting daily batch expiry scan for {BusinessDate}", today);

        var depletedCount = await dbContext.Batches
            .Where(batch => batch.AvailableQty + batch.ReservedQty <= 0 &&
                            batch.Status != BatchStatus.Depleted)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(batch => batch.Status, BatchStatus.Depleted),
                cancellationToken);

        var updatedCount = await dbContext.Batches
            .Where(batch => batch.AvailableQty + batch.ReservedQty > 0 &&
                            batch.Status != BatchStatus.Depleted)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    batch => batch.Status,
                    batch => batch.ExpDate < today
                        ? BatchStatus.Expired
                        : batch.ExpDate <= nearExpiryThreshold
                            ? BatchStatus.NearExpiry
                            : BatchStatus.Normal),
                cancellationToken);

        logger.LogInformation(
            "Daily batch expiry scan updated {UpdatedCount} batches and marked {DepletedCount} depleted batches for {BusinessDate}",
            updatedCount,
            depletedCount,
            today);
    }
}
