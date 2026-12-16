using FreshFruitMS.Domain.Common;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

internal static class EntityConfigurationExtensions
{
    public static EntityTypeBuilder<TEntity> ConfigureBaseEntity<TEntity>(
        this EntityTypeBuilder<TEntity> builder)
        where TEntity : BaseEntity
    {
        builder.HasKey(entity => entity.Id);
        builder.Property(entity => entity.Id).ValueGeneratedNever();
        builder.Property(entity => entity.CreatedAt).IsRequired();

        return builder;
    }
}
