using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("suppliers");
        builder.ConfigureBaseEntity();
        builder.Property(supplier => supplier.Name).HasMaxLength(200).IsRequired();
        builder.Property(supplier => supplier.ContactName).HasMaxLength(150);
        builder.Property(supplier => supplier.Phone).HasMaxLength(30);
        builder.Property(supplier => supplier.Email).HasMaxLength(254);
        builder.Property(supplier => supplier.Address).HasMaxLength(500);
        builder.Property(supplier => supplier.IsActive).HasDefaultValue(true);
        builder.HasIndex(supplier => supplier.Name);
    }
}
