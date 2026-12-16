using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.UnitTests;

internal sealed class TestAppDbContext(DbContextOptions<TestAppDbContext> options)
    : DbContext(options), IAppDbContext
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<InventoryVoucher> InventoryVouchers => Set<InventoryVoucher>();
    public DbSet<InventoryVoucherItem> InventoryVoucherItems => Set<InventoryVoucherItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderBatchAllocation> OrderBatchAllocations => Set<OrderBatchAllocation>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<ReturnRequestItem> ReturnRequestItems => Set<ReturnRequestItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .Ignore(user => user.CreatedVouchers)
            .Ignore(user => user.ApprovedVouchers)
            .Ignore(user => user.Orders)
            .Ignore(user => user.RequestedReturns)
            .Ignore(user => user.ReviewedReturns)
            .Ignore(user => user.AuditLogs)
            .Ignore(user => user.RefreshTokens);
        modelBuilder.Entity<RefreshToken>().Ignore(token => token.User);
        modelBuilder.Entity<AuditLog>()
            .Ignore(log => log.User)
            .Ignore(log => log.OldValues)
            .Ignore(log => log.NewValues);
        modelBuilder.Entity<Supplier>().Ignore(supplier => supplier.InventoryVouchers);
        modelBuilder.Entity<Product>()
            .Ignore(product => product.Category)
            .Ignore(product => product.Batches)
            .Ignore(product => product.InventoryVoucherItems)
            .Ignore(product => product.OrderItems);

        modelBuilder.Ignore<Category>();
        modelBuilder.Ignore<Batch>();
        modelBuilder.Ignore<InventoryVoucher>();
        modelBuilder.Ignore<InventoryVoucherItem>();
        modelBuilder.Ignore<Order>();
        modelBuilder.Ignore<OrderItem>();
        modelBuilder.Ignore<OrderBatchAllocation>();
        modelBuilder.Ignore<ReturnRequest>();
        modelBuilder.Ignore<ReturnRequestItem>();
    }
}
