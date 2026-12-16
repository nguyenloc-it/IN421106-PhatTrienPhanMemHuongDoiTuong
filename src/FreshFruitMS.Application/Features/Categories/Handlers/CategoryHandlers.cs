using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Categories.Commands;
using FreshFruitMS.Application.Features.Categories.DTOs;
using FreshFruitMS.Application.Features.Categories.Queries;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Categories.Handlers;

public sealed class CreateCategoryHandler(IAppDbContext db)
    : IRequestHandler<CreateCategoryCommand, Result<CategoryDto>>
{
    public async Task<Result<CategoryDto>> Handle(
        CreateCategoryCommand request,
        CancellationToken cancellationToken)
    {
        var category = new Category
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim()
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return Result<CategoryDto>.Success(category.ToDto(0));
    }
}

public sealed class UpdateCategoryHandler(IAppDbContext db)
    : IRequestHandler<UpdateCategoryCommand, Result<CategoryDto>>
{
    public async Task<Result<CategoryDto>> Handle(
        UpdateCategoryCommand request,
        CancellationToken cancellationToken)
    {
        var category = await db.Categories.SingleOrDefaultAsync(
            item => item.Id == request.Id,
            cancellationToken) ?? throw new EntityNotFoundException("Category", request.Id);
        category.Name = request.Name.Trim();
        category.Description = request.Description?.Trim();
        await db.SaveChangesAsync(cancellationToken);
        var productCount = await db.Products.CountAsync(
            product => product.CategoryId == category.Id,
            cancellationToken);
        return Result<CategoryDto>.Success(category.ToDto(productCount));
    }
}

public sealed class DeactivateCategoryHandler(IAppDbContext db)
    : IRequestHandler<DeactivateCategoryCommand, Result<CategoryDto>>
{
    public async Task<Result<CategoryDto>> Handle(
        DeactivateCategoryCommand request,
        CancellationToken cancellationToken)
    {
        var category = await db.Categories.SingleOrDefaultAsync(
            item => item.Id == request.Id,
            cancellationToken) ?? throw new EntityNotFoundException("Category", request.Id);
        category.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);
        var productCount = await db.Products.CountAsync(
            product => product.CategoryId == category.Id,
            cancellationToken);
        return Result<CategoryDto>.Success(category.ToDto(productCount));
    }
}

public sealed class GetCategoriesHandler(IAppDbContext db)
    : IRequestHandler<GetCategoriesQuery, PagedResult<CategoryDto>>
{
    public async Task<PagedResult<CategoryDto>> Handle(
        GetCategoriesQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Categories.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(category => category.Name.ToLower().Contains(search));
        }

        if (request.IsActive is not null)
        {
            query = query.Where(category => category.IsActive == request.IsActive);
        }

        query = (request.SortBy, request.SortDirection) switch
        {
            ("name", "desc") => query.OrderByDescending(category => category.Name),
            ("createdAt", "desc") => query.OrderByDescending(category => category.CreatedAt),
            ("createdAt", _) => query.OrderBy(category => category.CreatedAt),
            _ => query.OrderBy(category => category.Name)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(category => new CategoryDto(
                category.Id,
                category.Name,
                category.Description,
                category.IsActive,
                category.Products.Count,
                category.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<CategoryDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}

internal static class CategoryMappings
{
    public static CategoryDto ToDto(this Category category, int productCount) =>
        new(category.Id, category.Name, category.Description, category.IsActive, productCount, category.CreatedAt);
}
