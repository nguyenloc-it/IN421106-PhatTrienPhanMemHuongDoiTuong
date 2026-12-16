using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class ReturnRequestItemConfiguration : IEntityTypeConfiguration<ReturnRequestItem>
{
    public void Configure(EntityTypeBuilder<ReturnRequestItem> builder)
    {
        builder.ToTable("return_request_items", table =>
            table.HasCheckConstraint("ck_return_request_items_quantity_positive", "\"quantity\" > 0"));
        builder.ConfigureBaseEntity();
        builder.Property(item => item.Quantity).HasPrecision(10, 2);
        builder.Property(item => item.Condition).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(item => item.Note).HasMaxLength(500);

        builder.HasOne(item => item.ReturnRequest)
            .WithMany(request => request.Items)
            .HasForeignKey(item => item.ReturnRequestId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.OrderItem)
            .WithMany(orderItem => orderItem.ReturnRequestItems)
            .HasForeignKey(item => item.OrderItemId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Batch)
            .WithMany(batch => batch.ReturnRequestItems)
            .HasForeignKey(item => item.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
