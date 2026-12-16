using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items", table =>
        {
            table.HasCheckConstraint("ck_order_items_quantity_positive", "\"quantity\" > 0");
            table.HasCheckConstraint("ck_order_items_prices_non_negative", "\"unit_price\" >= 0 AND \"unit_cost_snapshot\" >= 0 AND \"line_total\" >= 0");
        });
        builder.ConfigureBaseEntity();
        builder.Property(item => item.Quantity).HasPrecision(10, 2);
        builder.Property(item => item.UnitPrice).HasPrecision(12, 0);
        builder.Property(item => item.UnitCostSnapshot).HasPrecision(12, 0);
        builder.Property(item => item.LineTotal).HasPrecision(14, 0);

        builder.HasOne(item => item.Order)
            .WithMany(order => order.Items)
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Product)
            .WithMany(product => product.OrderItems)
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
