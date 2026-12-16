using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Suppliers.Commands;
using FreshFruitMS.Application.Features.Suppliers.DTOs;
using FreshFruitMS.Application.Features.Suppliers.Queries;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Suppliers.Handlers;

public sealed class CreateSupplierHandler(IAppDbContext db)
    : IRequestHandler<CreateSupplierCommand, Result<SupplierDto>>
{
    public async Task<Result<SupplierDto>> Handle(
        CreateSupplierCommand request,
        CancellationToken cancellationToken)
    {
        var supplier = new Supplier
        {
            Name = request.Name.Trim(),
            ContactName = Clean(request.ContactName),
            Phone = Clean(request.Phone),
            Email = Clean(request.Email),
            Address = Clean(request.Address)
        };
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(cancellationToken);
        return Result<SupplierDto>.Success(supplier.ToDto(0));
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class UpdateSupplierHandler(IAppDbContext db)
    : IRequestHandler<UpdateSupplierCommand, Result<SupplierDto>>
{
    public async Task<Result<SupplierDto>> Handle(
        UpdateSupplierCommand request,
        CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.SingleOrDefaultAsync(
            item => item.Id == request.Id,
            cancellationToken) ?? throw new EntityNotFoundException("Supplier", request.Id);
        supplier.Name = request.Name.Trim();
        supplier.ContactName = Clean(request.ContactName);
        supplier.Phone = Clean(request.Phone);
        supplier.Email = Clean(request.Email);
        supplier.Address = Clean(request.Address);
        await db.SaveChangesAsync(cancellationToken);
        var receiptCount = await db.InventoryVouchers.CountAsync(
            voucher => voucher.SupplierId == supplier.Id,
            cancellationToken);
        return Result<SupplierDto>.Success(supplier.ToDto(receiptCount));
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class DeactivateSupplierHandler(IAppDbContext db)
    : IRequestHandler<DeactivateSupplierCommand, Result<SupplierDto>>
{
    public async Task<Result<SupplierDto>> Handle(
        DeactivateSupplierCommand request,
        CancellationToken cancellationToken)
    {
        var supplier = await db.Suppliers.SingleOrDefaultAsync(
            item => item.Id == request.Id,
            cancellationToken) ?? throw new EntityNotFoundException("Supplier", request.Id);
        supplier.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);
        var receiptCount = await db.InventoryVouchers.CountAsync(
            voucher => voucher.SupplierId == supplier.Id,
            cancellationToken);
        return Result<SupplierDto>.Success(supplier.ToDto(receiptCount));
    }
}

public sealed class GetSuppliersHandler(IAppDbContext db)
    : IRequestHandler<GetSuppliersQuery, PagedResult<SupplierDto>>
{
    public async Task<PagedResult<SupplierDto>> Handle(
        GetSuppliersQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Suppliers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(supplier =>
                supplier.Name.ToLower().Contains(search) ||
                (supplier.ContactName != null && supplier.ContactName.ToLower().Contains(search)) ||
                (supplier.Phone != null && supplier.Phone.Contains(search)));
        }

        if (request.IsActive is not null)
        {
            query = query.Where(supplier => supplier.IsActive == request.IsActive);
        }

        query = (request.SortBy, request.SortDirection) switch
        {
            ("name", "desc") => query.OrderByDescending(supplier => supplier.Name),
            ("createdAt", "desc") => query.OrderByDescending(supplier => supplier.CreatedAt),
            ("createdAt", _) => query.OrderBy(supplier => supplier.CreatedAt),
            _ => query.OrderBy(supplier => supplier.Name)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(supplier => new SupplierDto(
                supplier.Id,
                supplier.Name,
                supplier.ContactName,
                supplier.Phone,
                supplier.Email,
                supplier.Address,
                supplier.IsActive,
                supplier.InventoryVouchers.Count,
                supplier.CreatedAt))
            .ToListAsync(cancellationToken);
        return new PagedResult<SupplierDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}

internal static class SupplierMappings
{
    public static SupplierDto ToDto(this Supplier supplier, int receiptCount) =>
        new(supplier.Id, supplier.Name, supplier.ContactName, supplier.Phone, supplier.Email,
            supplier.Address, supplier.IsActive, receiptCount, supplier.CreatedAt);
}
