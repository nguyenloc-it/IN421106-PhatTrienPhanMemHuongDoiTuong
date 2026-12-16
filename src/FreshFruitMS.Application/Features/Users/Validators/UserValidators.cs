using System.Text;
using FluentValidation;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Users;
using FreshFruitMS.Application.Features.Users.Commands;
using FreshFruitMS.Application.Features.Users.Queries;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Users.Validators;

public sealed class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator(IAppDbContext db)
    {
        RuleFor(command => command.Username)
            .NotEmpty()
            .Length(3, 100)
            .Matches("^[A-Za-z0-9._-]+$")
            .MustAsync(async (username, cancellationToken) =>
                !await db.Users.AnyAsync(
                    user => user.Username.ToLower() == (username ?? string.Empty).Trim().ToLower(),
                    cancellationToken))
            .WithMessage("A user with this username already exists.");
        RuleFor(command => command.Password)
            .NotEmpty()
            .MinimumLength(12)
            .Must(password => password is not null && Encoding.UTF8.GetByteCount(password) <= 72)
            .WithMessage("Password must not exceed 72 UTF-8 bytes.");
        RuleFor(command => command.FullName).NotEmpty().MaximumLength(150);
        RuleFor(command => command.Role).Must(UserRoleMapper.IsSupported)
            .WithMessage("Role must be Admin, Cashier, or Warehouse.");
        RuleFor(command => command.Phone).MaximumLength(30);
        RuleFor(command => command.Email).EmailAddress().When(command => !string.IsNullOrWhiteSpace(command.Email));
        RuleFor(command => command.Email).MaximumLength(254);
    }
}

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.FullName).NotEmpty().MaximumLength(150);
        RuleFor(command => command.Role).Must(UserRoleMapper.IsSupported)
            .WithMessage("Role must be Admin, Cashier, or Warehouse.");
        RuleFor(command => command.Phone).MaximumLength(30);
        RuleFor(command => command.Email).EmailAddress().When(command => !string.IsNullOrWhiteSpace(command.Email));
        RuleFor(command => command.Email).MaximumLength(254);
    }
}

public sealed class ResetUserPasswordValidator : AbstractValidator<ResetUserPasswordCommand>
{
    public ResetUserPasswordValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Password)
            .NotEmpty()
            .MinimumLength(12)
            .Must(password => password is not null && Encoding.UTF8.GetByteCount(password) <= 72)
            .WithMessage("Password must not exceed 72 UTF-8 bytes.");
    }
}

public sealed class GetUsersValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PaginationParams.MaximumPageSize);
        RuleFor(query => query.Search).MaximumLength(150);
        RuleFor(query => query.Role).Must(role => role is null || UserRoleMapper.IsSupported(role));
        RuleFor(query => query.SortBy).Must(value => value is "username" or "fullName" or "createdAt");
        RuleFor(query => query.SortDirection).Must(value => value is "asc" or "desc");
    }
}
