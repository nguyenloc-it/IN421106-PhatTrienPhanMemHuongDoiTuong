using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.ConfigureBaseEntity();
        builder.Property(user => user.Username).HasMaxLength(100).IsRequired();
        builder.Property(user => user.PasswordHash).HasMaxLength(250).IsRequired();
        builder.Property(user => user.FullName).HasMaxLength(200).IsRequired();
        builder.Property(user => user.Role).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(user => user.Phone).HasMaxLength(30);
        builder.Property(user => user.Email).HasMaxLength(254);
        builder.Property(user => user.IsActive).HasDefaultValue(true);
        builder.HasIndex(user => user.Username).IsUnique();
        builder.HasIndex(user => user.Email).IsUnique().HasFilter("\"email\" IS NOT NULL");
    }
}
