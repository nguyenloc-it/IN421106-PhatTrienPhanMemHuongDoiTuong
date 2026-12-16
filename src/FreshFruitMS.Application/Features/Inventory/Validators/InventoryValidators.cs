using FluentValidation;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Inventory;
using FreshFruitMS.Application.Features.Inventory.Commands;
using FreshFruitMS.Application.Features.Inventory.Queries;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Inventory.Validators;

public sealed class ImportStockValidator : AbstractValidator<ImportStockCommand>
{
    public ImportStockValidator(IAppDbContext db)
    {
        RuleFor(command => command.SupplierId)
            .NotEmpty()
            .MustAsync(async (supplierId, cancellationToken) =>
                await db.Suppliers.AnyAsync(
                    supplier => supplier.Id == supplierId && supplier.IsActive,
                    cancellationToken))
            .WithMessage("The selected active supplier does not exist.");
        RuleFor(command => command.Items)
            .NotNull()
            .NotEmpty()
            .Must(items => items is not null && items.Count <= 100);
        RuleForEach(command => command.Items).ChildRules(line =>
        {
            line.RuleFor(item => item.ProductId).NotEmpty();
            line.RuleFor(item => item.Quantity).GreaterThan(0);
            line.RuleFor(item => item.UnitCost).GreaterThan(0);
            line.RuleFor(item => item.MfgDate)
                .Must(date => date <= BusinessDate.Today)
                .WithMessage("Manufacturing/harvest date cannot be in the future.");
            line.RuleFor(item => item.ExpDate)
                .Must((item, date) => date > item.MfgDate && date >= BusinessDate.Today)
                .WithMessage("Expiry date must be after manufacturing date and cannot be in the past.");
        });
        RuleFor(command => command)
            .MustAsync(async (command, cancellationToken) =>
            {
                if (command.Items is null)
                {
                    return false;
                }

                var ids = command.Items.Select(item => item.ProductId).Distinct().ToArray();
                return await db.Products.CountAsync(
                    product => ids.Contains(product.Id) && product.IsActive,
                    cancellationToken) == ids.Length;
            })
            .WithMessage("Every imported product must exist and be active.");
    }
}

public sealed class CreateStockAuditValidator : AbstractValidator<CreateStockAuditCommand>
{
    public CreateStockAuditValidator(IAppDbContext db)
    {
        RuleFor(command => command.ReasonNote).NotEmpty().MinimumLength(10).MaximumLength(1000);
        RuleFor(command => command.Items)
            .NotNull()
            .NotEmpty()
            .Must(items => items is not null && items.Count <= 200);
        RuleForEach(command => command.Items).ChildRules(line =>
        {
            line.RuleFor(item => item.BatchId).NotEmpty();
            line.RuleFor(item => item.CountedQty).GreaterThanOrEqualTo(0);
        });
        RuleFor(command => command.Items)
            .Must(items => items is not null &&
                           items.Select(item => item.BatchId).Distinct().Count() == items.Count)
            .WithMessage("A batch may only appear once in a stock audit.");
        RuleFor(command => command)
            .MustAsync(async (command, cancellationToken) =>
            {
                if (command.Items is null)
                {
                    return false;
                }

                var ids = command.Items.Select(item => item.BatchId).Distinct().ToArray();
                return await db.Batches.CountAsync(batch => ids.Contains(batch.Id), cancellationToken) == ids.Length;
            })
            .WithMessage("One or more audited batches do not exist.");
    }
}

public sealed class CreateWasteVoucherValidator : AbstractValidator<CreateWasteVoucherCommand>
{
    public CreateWasteVoucherValidator(IAppDbContext db)
    {
        RuleFor(command => command.ReasonNote).NotEmpty().MinimumLength(10).MaximumLength(1000);
        RuleFor(command => command.Items)
            .NotNull()
            .NotEmpty()
            .Must(items => items is not null && items.Count <= 100);
        RuleForEach(command => command.Items).ChildRules(line =>
        {
            line.RuleFor(item => item.BatchId).NotEmpty();
            line.RuleFor(item => item.Quantity).GreaterThan(0);
        });
        RuleFor(command => command.Items)
            .Must(items => items is not null &&
                           items.Select(item => item.BatchId).Distinct().Count() == items.Count)
            .WithMessage("A batch may only appear once in a waste voucher.");
        RuleFor(command => command)
            .MustAsync(async (command, cancellationToken) =>
            {
                if (command.Items is null)
                {
                    return false;
                }

                var ids = command.Items.Select(item => item.BatchId).Distinct().ToArray();
                return await db.Batches.CountAsync(batch => ids.Contains(batch.Id), cancellationToken) == ids.Length;
            })
            .WithMessage("One or more waste batches do not exist.");
    }
}

public sealed class ApproveWasteVoucherValidator : AbstractValidator<ApproveWasteVoucherCommand>
{
    public ApproveWasteVoucherValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}

public sealed class GetBatchesValidator : AbstractValidator<GetBatchesQuery>
{
    public GetBatchesValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PaginationParams.MaximumPageSize);
        RuleFor(query => query.Search).MaximumLength(150);
        RuleFor(query => query.SortBy).Must(value => value is "expDate" or "batchCode" or "availableQty");
        RuleFor(query => query.SortDirection).Must(value => value is "asc" or "desc");
    }
}

public sealed class GetInventoryVouchersValidator : AbstractValidator<GetInventoryVouchersQuery>
{
    public GetInventoryVouchersValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PaginationParams.MaximumPageSize);
        RuleFor(query => query.Search).MaximumLength(25);
        RuleFor(query => query.SortBy).Must(value => value is "createdAt" or "voucherCode" or "totalCost");
        RuleFor(query => query.SortDirection).Must(value => value is "asc" or "desc");
        RuleFor(query => query.ToDate)
            .Must((query, toDate) => toDate is null || query.FromDate is null || toDate >= query.FromDate)
            .WithMessage("ToDate must be on or after FromDate.");
    }
}

public sealed class GetLowStockValidator : AbstractValidator<GetLowStockQuery>
{
    public GetLowStockValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PaginationParams.MaximumPageSize);
        RuleFor(query => query.Search).MaximumLength(150);
        RuleFor(query => query.SortBy).Must(value => value is "availableQty" or "productName");
        RuleFor(query => query.SortDirection).Must(value => value is "asc" or "desc");
    }
}
