using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreshFruitMS.Infrastructure.Persistence.Configurations;

public sealed class ReturnRequestConfiguration : IEntityTypeConfiguration<ReturnRequest>
{
    public void Configure(EntityTypeBuilder<ReturnRequest> builder)
    {
        builder.ToTable("return_requests");
        builder.ConfigureBaseEntity();
        builder.Property(request => request.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(request => request.Reason).HasMaxLength(1000).IsRequired();
        builder.HasIndex(request => new { request.OrderId, request.Status });

        builder.HasOne(request => request.Order)
            .WithMany(order => order.ReturnRequests)
            .HasForeignKey(request => request.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(request => request.RequestedByUser)
            .WithMany(user => user.RequestedReturns)
            .HasForeignKey(request => request.RequestedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(request => request.ReviewedByUser)
            .WithMany(user => user.ReviewedReturns)
            .HasForeignKey(request => request.ReviewedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
