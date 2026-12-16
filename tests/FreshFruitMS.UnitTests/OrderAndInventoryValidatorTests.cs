using FreshFruitMS.Application.Authentication.Commands;
using FreshFruitMS.Application.Authentication.Validators;
using FreshFruitMS.Application.Features.Inventory.Commands;
using FreshFruitMS.Application.Features.Inventory.Validators;
using FreshFruitMS.Application.Features.Orders.Commands;
using FreshFruitMS.Application.Features.Orders.Validators;
using FreshFruitMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.UnitTests;

public sealed class OrderAndInventoryValidatorTests
{
    [Fact]
    public void Pos_order_requires_an_idempotency_key()
    {
        var validator = new CreateOrderValidator();
        var result = validator.Validate(new CreateOrderCommand(
            Domain.Enums.OrderChannel.Pos,
            [new CreateOrderLine(Guid.NewGuid(), 1)],
            Domain.Enums.PaymentMethod.Cash));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateOrderCommand.IdempotencyKey));
    }

    [Fact]
    public async Task Import_validator_rejects_expiry_not_after_manufacturing_date()
    {
        await using var db = CreateContext();
        var supplier = new Supplier { Name = "Test supplier", IsActive = true };
        var product = new Product { SkuCode = "FR-IM-001", ProductName = "Test fruit", IsActive = true };
        db.Suppliers.Add(supplier);
        db.Products.Add(product);
        await db.SaveChangesAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var validator = new ImportStockValidator(db);

        var result = await validator.ValidateAsync(new ImportStockCommand(
            supplier.Id,
            [new ImportStockLine(
                product.Id,
                2,
                100,
                today.AddDays(-1),
                today.AddDays(-1))]));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName.Contains("ExpDate"));
    }

    private static TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestAppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new TestAppDbContext(options);
    }
}
