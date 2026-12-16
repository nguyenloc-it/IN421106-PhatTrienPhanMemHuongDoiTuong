using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products", table =>
        {
            table.HasCheckConstraint("ck_products_retail_price_positive", "\"retail_price\" > 0");
            table.HasCheckConstraint("ck_products_wholesale_price_positive", "\"wholesale_price\" IS NULL OR \"wholesale_price\" > 0");
            table.HasCheckConstraint("ck_products_promo_less_retail", "\"promo_price\" IS NULL OR (\"promo_price\" > 0 AND \"promo_price\" < \"retail_price\")");
            table.HasCheckConstraint("ck_products_min_stock_non_negative", "\"min_stock\" >= 0");
        });

        builder.ConfigureBaseEntity();
        builder.Property(product => product.SkuCode).HasMaxLength(20).IsRequired();
        builder.Property(product => product.ProductName).HasMaxLength(150).IsRequired();
        builder.Property(product => product.UnitOfMeasure).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(product => product.RetailPrice).HasPrecision(12, 0);
        builder.Property(product => product.WholesalePrice).HasPrecision(12, 0);
        builder.Property(product => product.PromoPrice).HasPrecision(12, 0);
        builder.Property(product => product.MinStock).HasPrecision(10, 2);
        builder.Property(product => product.IsActive).HasDefaultValue(true);
        builder.Property(product => product.Version).IsRowVersion();
        builder.HasIndex(product => product.SkuCode).IsUnique();

        builder.HasOne(product => product.Category)
            .WithMany(category => category.Products)
            .HasForeignKey(product => product.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
