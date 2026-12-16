using System.Text;
using System.Text.RegularExpressions;
using FluentValidation;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Products.Commands;
using FreshFruitMS.Application.Features.Products.Queries;
using FreshFruitMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Products.Validators;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    private static readonly Regex SkuPattern = new("^FR-[A-Z]{2,3}-\\d{3}$", RegexOptions.Compiled);
    private static readonly Regex NamePattern =
        new("^[\\p{L}\\p{M}\\d\\s\\-()/]+$", RegexOptions.Compiled);

    public CreateProductValidator(IAppDbContext db)
    {
        RuleFor(command => command.SkuCode)
            .NotEmpty()
            .MaximumLength(20)
            .Matches(SkuPattern)
            .WithMessage("SKU must follow FR-[LOAI]-[STT], for example FR-NK-001.")
            .MustAsync(async (sku, cancellationToken) =>
                !await db.Products.AnyAsync(
                    product => product.SkuCode.ToLower() == (sku ?? string.Empty).Trim().ToLower(),
                    cancellationToken))
            .WithMessage("A product with this SKU already exists.");
        RuleFor(command => command.ProductName)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(150)
            .Matches(NamePattern)
            .WithMessage("Product name contains unsupported characters.");
        RuleFor(command => command.CategoryId)
            .NotEmpty()
            .MustAsync(async (id, cancellationToken) =>
                await db.Categories.AnyAsync(category => category.Id == id && category.IsActive, cancellationToken))
            .WithMessage("The selected active category does not exist.");
        RuleFor(command => command.UnitOfMeasure)
            .Must(IsUnitOfMeasure)
            .WithMessage("Unit of measure must be KG, HOP, TRAI, GIO, or THUNG.");
        RuleFor(command => command.RetailPrice).GreaterThan(0);
        RuleFor(command => command.WholesalePrice).GreaterThan(0).When(command => command.WholesalePrice.HasValue);
        RuleFor(command => command.PromoPrice)
            .GreaterThan(0)
            .LessThan(command => command.RetailPrice)
            .When(command => command.PromoPrice.HasValue);
        RuleFor(command => command.MinStock).GreaterThanOrEqualTo(0);
    }

    internal static bool IsUnitOfMeasure(string? value) =>
        Enum.TryParse<UnitOfMeasure>(value, true, out var unit) && Enum.IsDefined(unit);
}

public sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator(IAppDbContext db)
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.ProductName)
            .NotEmpty()
            .MinimumLength(3)
            .MaximumLength(150)
            .Matches("^[\\p{L}\\p{M}\\d\\s\\-()/]+$")
            .WithMessage("Product name contains unsupported characters.");
        RuleFor(command => command.CategoryId)
            .NotEmpty()
            .MustAsync(async (id, cancellationToken) =>
                await db.Categories.AnyAsync(category => category.Id == id && category.IsActive, cancellationToken))
            .WithMessage("The selected active category does not exist.");
        RuleFor(command => command.UnitOfMeasure)
            .Must(CreateProductValidator.IsUnitOfMeasure)
            .WithMessage("Unit of measure must be KG, HOP, TRAI, GIO, or THUNG.");
        RuleFor(command => command.MinStock).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateProductPriceValidator : AbstractValidator<UpdateProductPriceCommand>
{
    public UpdateProductPriceValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.RetailPrice).GreaterThan(0);
        RuleFor(command => command.WholesalePrice).GreaterThan(0).When(command => command.WholesalePrice.HasValue);
        RuleFor(command => command.PromoPrice)
            .GreaterThan(0)
            .LessThan(command => command.RetailPrice)
            .When(command => command.PromoPrice.HasValue);
    }
}

public sealed class DeactivateProductValidator : AbstractValidator<DeactivateProductCommand>
{
    public DeactivateProductValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}

public sealed class GetProductsValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PaginationParams.MaximumPageSize);
        RuleFor(query => query.Search).MaximumLength(150);
        RuleFor(query => query.SortBy).Must(value => value is "productName" or "skuCode" or "retailPrice" or "createdAt");
        RuleFor(query => query.SortDirection).Must(value => value is "asc" or "desc");
    }
}
