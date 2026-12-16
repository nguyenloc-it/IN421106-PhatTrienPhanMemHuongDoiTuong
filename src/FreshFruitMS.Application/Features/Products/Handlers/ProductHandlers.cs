using System.Text.Json;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Products.Commands;
using FreshFruitMS.Application.Features.Products.DTOs;
using FreshFruitMS.Application.Features.Products.Queries;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Products.Handlers;

public sealed class CreateProductHandler(IAppDbContext db)
    : IRequestHandler<CreateProductCommand, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(
        CreateProductCommand request,
        CancellationToken cancellationToken)
    {
        var product = new Product
        {
            SkuCode = request.SkuCode.Trim().ToUpperInvariant(),
            ProductName = request.ProductName.Trim(),
            CategoryId = request.CategoryId,
            UnitOfMeasure = Enum.Parse<UnitOfMeasure>(request.UnitOfMeasure, true),
            RetailPrice = request.RetailPrice,
            WholesalePrice = request.WholesalePrice,
            PromoPrice = request.PromoPrice,
            MinStock = request.MinStock
        };
        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return Result<ProductDto>.Success(await ProductMappings.ToDtoAsync(db, product, cancellationToken));
    }
}

public sealed class UpdateProductHandler(IAppDbContext db)
    : IRequestHandler<UpdateProductCommand, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(
        UpdateProductCommand request,
        CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(
            item => item.Id == request.Id,
            cancellationToken) ?? throw new EntityNotFoundException("Product", request.Id);
        product.ProductName = request.ProductName.Trim();
        product.CategoryId = request.CategoryId;
        product.UnitOfMeasure = Enum.Parse<UnitOfMeasure>(request.UnitOfMeasure, true);
        product.MinStock = request.MinStock;
        product.IsActive = request.IsActive;
        await ProductConcurrency.SaveWithConcurrencyHandlingAsync(db, cancellationToken);
        return Result<ProductDto>.Success(await ProductMappings.ToDtoAsync(db, product, cancellationToken));
    }
}

public sealed class UpdateProductPriceHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<UpdateProductPriceCommand, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(
        UpdateProductPriceCommand request,
        CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(
            item => item.Id == request.Id,
            cancellationToken) ?? throw new EntityNotFoundException("Product", request.Id);
        var oldValues = new
        {
            product.RetailPrice,
            product.WholesalePrice,
            product.PromoPrice
        };

        var totalAvailable = await db.Batches
            .Where(batch => batch.ProductId == product.Id && batch.AvailableQty > 0)
            .SumAsync(batch => batch.AvailableQty, cancellationToken);
        var averageCost = totalAvailable == 0
            ? 0
            : await db.Batches
                .Where(batch => batch.ProductId == product.Id && batch.AvailableQty > 0)
                .SumAsync(batch => batch.CostPrice * batch.AvailableQty, cancellationToken) / totalAvailable;
        var minimumSalePrice = request.PromoPrice ?? request.RetailPrice;

        if (averageCost > 0 && minimumSalePrice < averageCost && !request.ConfirmNegativeMargin)
        {
            throw new NegativeMarginConfirmationRequiredException(averageCost);
        }

        product.RetailPrice = request.RetailPrice;
        product.WholesalePrice = request.WholesalePrice;
        product.PromoPrice = request.PromoPrice;
        db.AuditLogs.Add(new AuditLog
        {
            UserId = currentUser.UserId,
            Action = "ProductPriceUpdated",
            EntityName = nameof(Product),
            EntityId = product.Id.ToString(),
            OldValues = JsonDocument.Parse(JsonSerializer.Serialize(oldValues)),
            NewValues = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                product.RetailPrice,
                product.WholesalePrice,
                product.PromoPrice,
                averageCost
            })),
            IpAddress = currentUser.IpAddress
        });

        await ProductConcurrency.SaveWithConcurrencyHandlingAsync(db, cancellationToken);
        return Result<ProductDto>.Success(await ProductMappings.ToDtoAsync(db, product, cancellationToken));
    }
}

public sealed class DeactivateProductHandler(IAppDbContext db)
    : IRequestHandler<DeactivateProductCommand, Result<ProductDto>>
{
    public async Task<Result<ProductDto>> Handle(
        DeactivateProductCommand request,
        CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(
            item => item.Id == request.Id,
            cancellationToken) ?? throw new EntityNotFoundException("Product", request.Id);
        product.IsActive = false;
        await ProductConcurrency.SaveWithConcurrencyHandlingAsync(db, cancellationToken);
        return Result<ProductDto>.Success(await ProductMappings.ToDtoAsync(db, product, cancellationToken));
    }
}

public sealed class GetProductsHandler(IAppDbContext db)
    : IRequestHandler<GetProductsQuery, PagedResult<ProductDto>>
{
    public async Task<PagedResult<ProductDto>> Handle(
        GetProductsQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Products.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(product =>
                product.SkuCode.ToLower().Contains(search) ||
                product.ProductName.ToLower().Contains(search));
        }

        if (request.CategoryId is not null)
        {
            query = query.Where(product => product.CategoryId == request.CategoryId);
        }

        if (request.IsActive is not null)
        {
            query = query.Where(product => product.IsActive == request.IsActive);
        }

        query = (request.SortBy, request.SortDirection) switch
        {
            ("skuCode", "desc") => query.OrderByDescending(product => product.SkuCode),
            ("skuCode", _) => query.OrderBy(product => product.SkuCode),
            ("retailPrice", "desc") => query.OrderByDescending(product => product.RetailPrice),
            ("retailPrice", _) => query.OrderBy(product => product.RetailPrice),
            ("createdAt", "desc") => query.OrderByDescending(product => product.CreatedAt),
            ("createdAt", _) => query.OrderBy(product => product.CreatedAt),
            ("productName", "desc") => query.OrderByDescending(product => product.ProductName),
            _ => query.OrderBy(product => product.ProductName)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(product => new ProductDto(
                product.Id,
                product.SkuCode,
                product.ProductName,
                product.CategoryId,
                product.Category.Name,
                product.UnitOfMeasure.ToString(),
                product.RetailPrice,
                product.WholesalePrice,
                product.PromoPrice,
                product.MinStock,
                product.Batches.Sum(batch => batch.AvailableQty),
                product.IsActive,
                product.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}

internal static class ProductMappings
{
    public static async Task<ProductDto> ToDtoAsync(
        IAppDbContext db,
        Product product,
        CancellationToken cancellationToken)
    {
        var categoryName = await db.Categories
            .Where(category => category.Id == product.CategoryId)
            .Select(category => category.Name)
            .SingleAsync(cancellationToken);
        var availableStock = await db.Batches
            .Where(batch => batch.ProductId == product.Id)
            .SumAsync(batch => batch.AvailableQty, cancellationToken);
        return new ProductDto(
            product.Id,
            product.SkuCode,
            product.ProductName,
            product.CategoryId,
            categoryName,
            product.UnitOfMeasure.ToString().ToUpperInvariant(),
            product.RetailPrice,
            product.WholesalePrice,
            product.PromoPrice,
            product.MinStock,
            availableStock,
            product.IsActive,
            product.CreatedAt);
    }
}

internal static class ProductConcurrency
{
    public static async Task SaveWithConcurrencyHandlingAsync(
        IAppDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException("The product was updated by another user. Reload it and try again.");
        }
    }
}
