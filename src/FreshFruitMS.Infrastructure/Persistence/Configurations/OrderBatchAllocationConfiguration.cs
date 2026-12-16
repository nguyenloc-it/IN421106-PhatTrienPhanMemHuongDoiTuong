using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class OrderBatchAllocationConfiguration : IEntityTypeConfiguration<OrderBatchAllocation>
{
    public void Configure(EntityTypeBuilder<OrderBatchAllocation> builder)
    {
        builder.ToTable("order_batch_allocations", table =>
        {
            table.HasCheckConstraint("ck_order_batch_allocations_quantity_positive", "\"allocated_qty\" > 0");
            table.HasCheckConstraint("ck_order_batch_allocations_cost_non_negative", "\"unit_cost_snapshot\" >= 0");
        });
        builder.ConfigureBaseEntity();
        builder.Property(allocation => allocation.AllocatedQty).HasPrecision(10, 2);
        builder.Property(allocation => allocation.UnitCostSnapshot).HasPrecision(12, 0);
        builder.HasIndex(allocation => new { allocation.OrderItemId, allocation.BatchId }).IsUnique();

        builder.HasOne(allocation => allocation.OrderItem)
            .WithMany(item => item.BatchAllocations)
            .HasForeignKey(allocation => allocation.OrderItemId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(allocation => allocation.Batch)
            .WithMany(batch => batch.OrderBatchAllocations)
            .HasForeignKey(allocation => allocation.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
