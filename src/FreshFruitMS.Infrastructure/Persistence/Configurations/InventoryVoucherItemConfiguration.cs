using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class InventoryVoucherItemConfiguration : IEntityTypeConfiguration<InventoryVoucherItem>
{
    public void Configure(EntityTypeBuilder<InventoryVoucherItem> builder)
    {
        builder.ToTable("inventory_voucher_items", table =>
        {
            table.HasCheckConstraint("ck_inventory_voucher_items_quantity_positive", "\"quantity\" > 0");
            table.HasCheckConstraint("ck_inventory_voucher_items_cost_non_negative", "\"unit_cost\" >= 0 AND \"total_cost\" >= 0");
            table.HasCheckConstraint("ck_inventory_voucher_items_stock_delta_non_zero", "\"stock_delta\" IS NULL OR \"stock_delta\" <> 0");
        });
        builder.ConfigureBaseEntity();
        builder.Property(item => item.Quantity).HasPrecision(10, 2);
        builder.Property(item => item.UnitCost).HasPrecision(12, 0);
        builder.Property(item => item.TotalCost).HasPrecision(14, 0);
        builder.Property(item => item.StockDelta).HasPrecision(10, 2);
        builder.HasIndex(item => new { item.InventoryVoucherId, item.BatchId }).IsUnique();

        builder.HasOne(item => item.InventoryVoucher)
            .WithMany(voucher => voucher.Items)
            .HasForeignKey(item => item.InventoryVoucherId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Product)
            .WithMany(product => product.InventoryVoucherItems)
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Batch)
            .WithMany(batch => batch.InventoryVoucherItems)
            .HasForeignKey(item => item.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
