using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class BatchConfiguration : IEntityTypeConfiguration<Batch>
{
    public void Configure(EntityTypeBuilder<Batch> builder)
    {
        builder.ToTable("batches", table =>
        {
            table.HasCheckConstraint("ck_batches_dates", "\"exp_date\" > \"mfg_date\"");
            table.HasCheckConstraint("ck_batches_cost_price_non_negative", "\"cost_price\" >= 0");
            table.HasCheckConstraint("ck_batches_quantities_non_negative", "\"initial_qty\" >= 0 AND \"available_qty\" >= 0 AND \"reserved_qty\" >= 0");
        });

        builder.ConfigureBaseEntity();
        builder.Property(batch => batch.BatchCode).HasMaxLength(30).IsRequired();
        builder.Property(batch => batch.MfgDate).HasColumnType("date");
        builder.Property(batch => batch.ExpDate).HasColumnType("date");
        builder.Property(batch => batch.CostPrice).HasPrecision(12, 0);
        builder.Property(batch => batch.InitialQty).HasPrecision(10, 2);
        builder.Property(batch => batch.AvailableQty).HasPrecision(10, 2);
        builder.Property(batch => batch.ReservedQty).HasPrecision(10, 2);
        builder.Property(batch => batch.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(batch => batch.Version).IsRowVersion();
        builder.HasIndex(batch => batch.BatchCode).IsUnique();
        builder.HasIndex(batch => new { batch.ProductId, batch.ExpDate })
            .HasDatabaseName("ix_batches_fefo")
            .HasFilter("\"status\" <> 'Expired' AND \"available_qty\" > 0");
        builder.HasIndex(batch => new { batch.ExpDate, batch.Status })
            .HasDatabaseName("ix_batches_expiry_scan")
            .HasFilter("\"available_qty\" > 0");

        builder.HasOne(batch => batch.Product)
            .WithMany(product => product.Batches)
            .HasForeignKey(batch => batch.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
