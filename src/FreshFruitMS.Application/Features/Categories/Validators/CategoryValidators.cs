using FluentValidation;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Categories.Commands;
using FreshFruitMS.Application.Features.Categories.Queries;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Categories.Validators;

public sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator(IAppDbContext db)
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(150)
            .MustAsync(async (name, cancellationToken) =>
                !await db.Categories.AnyAsync(
                    category => category.Name.ToLower() == (name ?? string.Empty).Trim().ToLower(),
                    cancellationToken))
            .WithMessage("A category with this name already exists.");
        RuleFor(command => command.Description).MaximumLength(500);
    }
}

public sealed class UpdateCategoryValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryValidator(IAppDbContext db)
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(150)
            .MustAsync(async (command, name, cancellationToken) =>
                !await db.Categories.AnyAsync(
                    category => category.Id != command.Id &&
                                category.Name.ToLower() == (name ?? string.Empty).Trim().ToLower(),
                    cancellationToken))
            .WithMessage("A category with this name already exists.");
        RuleFor(command => command.Description).MaximumLength(500);
    }
}

public sealed class DeactivateCategoryValidator : AbstractValidator<DeactivateCategoryCommand>
{
    public DeactivateCategoryValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}

public sealed class GetCategoriesValidator : AbstractValidator<GetCategoriesQuery>
{
    public GetCategoriesValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PaginationParams.MaximumPageSize);
        RuleFor(query => query.Search).MaximumLength(150);
        RuleFor(query => query.SortBy).Must(value => value is "name" or "createdAt");
        RuleFor(query => query.SortDirection).Must(value => value is "asc" or "desc");
    }
}
