using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders", table =>
        {
            table.HasCheckConstraint("ck_orders_amounts_non_negative", "\"total_amount\" >= 0 AND \"total_cogs\" >= 0");
            table.HasCheckConstraint("ck_orders_online_customer_details", "\"channel\" <> 'Online' OR (\"customer_name\" IS NOT NULL AND \"customer_phone\" IS NOT NULL AND \"delivery_address\" IS NOT NULL)");
        });
        builder.ConfigureBaseEntity();
        builder.Property(order => order.OrderCode).HasMaxLength(30).IsRequired();
        builder.Property(order => order.IdempotencyKey).HasMaxLength(100);
        builder.Property(order => order.RequestFingerprint).HasMaxLength(64);
        builder.Property(order => order.Channel).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(order => order.TotalAmount).HasPrecision(14, 0);
        builder.Property(order => order.TotalCogs).HasPrecision(14, 0);
        builder.Property(order => order.CancelReason).HasMaxLength(1000);
        builder.Property(order => order.CustomerName).HasMaxLength(150);
        builder.Property(order => order.CustomerPhone).HasMaxLength(30);
        builder.Property(order => order.DeliveryAddress).HasMaxLength(500);
        builder.Property(order => order.PaymentMethod).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(order => order.PaymentStatus).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.HasIndex(order => order.OrderCode).IsUnique();
        builder.HasIndex(order => order.IdempotencyKey).IsUnique();
        builder.HasIndex(order => new { order.Status, order.CreatedAt });

        builder.HasOne(order => order.CreatedByUser)
            .WithMany(user => user.Orders)
            .HasForeignKey(order => order.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
