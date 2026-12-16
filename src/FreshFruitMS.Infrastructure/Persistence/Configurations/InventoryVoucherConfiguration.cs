using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class InventoryVoucherConfiguration : IEntityTypeConfiguration<InventoryVoucher>
{
    public void Configure(EntityTypeBuilder<InventoryVoucher> builder)
    {
        builder.ToTable("inventory_vouchers", table =>
            table.HasCheckConstraint("ck_inventory_vouchers_total_cost_non_negative", "\"total_cost_value\" >= 0"));
        builder.ConfigureBaseEntity();
        builder.Property(voucher => voucher.VoucherCode).HasMaxLength(25).IsRequired();
        builder.Property(voucher => voucher.TransactionType).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(voucher => voucher.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(voucher => voucher.TotalCostValue).HasPrecision(14, 0);
        builder.Property(voucher => voucher.ReasonNote).HasMaxLength(1000);
        builder.HasIndex(voucher => voucher.VoucherCode).IsUnique();
        builder.HasIndex(voucher => new { voucher.TransactionType, voucher.Status, voucher.CreatedAt });

        builder.HasOne(voucher => voucher.Order)
            .WithMany(order => order.InventoryVouchers)
            .HasForeignKey(voucher => voucher.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(voucher => voucher.Supplier)
            .WithMany(supplier => supplier.InventoryVouchers)
            .HasForeignKey(voucher => voucher.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(voucher => voucher.CreatedByUser)
            .WithMany(user => user.CreatedVouchers)
            .HasForeignKey(voucher => voucher.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(voucher => voucher.ApprovedByUser)
            .WithMany(user => user.ApprovedVouchers)
            .HasForeignKey(voucher => voucher.ApprovedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
