using FluentValidation;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Suppliers.Commands;
using FreshFruitMS.Application.Features.Suppliers.Queries;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Suppliers.Validators;

public sealed class CreateSupplierValidator : AbstractValidator<CreateSupplierCommand>
{
    public CreateSupplierValidator(IAppDbContext db)
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(200)
            .MustAsync(async (name, cancellationToken) =>
                !await db.Suppliers.AnyAsync(
                    supplier => supplier.Name.ToLower() == (name ?? string.Empty).Trim().ToLower(),
                    cancellationToken))
            .WithMessage("A supplier with this name already exists.");
        RuleFor(command => command.ContactName).MaximumLength(150);
        RuleFor(command => command.Phone).MaximumLength(30);
        RuleFor(command => command.Email).EmailAddress().When(command => !string.IsNullOrWhiteSpace(command.Email));
        RuleFor(command => command.Email).MaximumLength(254);
        RuleFor(command => command.Address).MaximumLength(500);
    }
}

public sealed class UpdateSupplierValidator : AbstractValidator<UpdateSupplierCommand>
{
    public UpdateSupplierValidator(IAppDbContext db)
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(200)
            .MustAsync(async (command, name, cancellationToken) =>
                !await db.Suppliers.AnyAsync(
                    supplier => supplier.Id != command.Id &&
                                supplier.Name.ToLower() == (name ?? string.Empty).Trim().ToLower(),
                    cancellationToken))
            .WithMessage("A supplier with this name already exists.");
        RuleFor(command => command.ContactName).MaximumLength(150);
        RuleFor(command => command.Phone).MaximumLength(30);
        RuleFor(command => command.Email).EmailAddress().When(command => !string.IsNullOrWhiteSpace(command.Email));
        RuleFor(command => command.Email).MaximumLength(254);
        RuleFor(command => command.Address).MaximumLength(500);
    }
}

public sealed class DeactivateSupplierValidator : AbstractValidator<DeactivateSupplierCommand>
{
    public DeactivateSupplierValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}

public sealed class GetSuppliersValidator : AbstractValidator<GetSuppliersQuery>
{
    public GetSuppliersValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PaginationParams.MaximumPageSize);
        RuleFor(query => query.Search).MaximumLength(200);
        RuleFor(query => query.SortBy).Must(value => value is "name" or "createdAt");
        RuleFor(query => query.SortDirection).Must(value => value is "asc" or "desc");
    }
}
