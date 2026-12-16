using FluentValidation;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Orders.Commands;
using FreshFruitMS.Application.Features.Orders.Queries;

namespace FreshFruitMS.Application.Features.Orders.Validators;

public sealed class CreateOrderValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderValidator()
    {
        RuleFor(command => command.Items)
            .NotNull()
            .NotEmpty()
            .Must(items => items is not null && items.Count <= 100);
        RuleFor(command => command.Items)
            .Must(items => items is null || items.Select(item => item.ProductId).Distinct().Count() == items.Count)
            .WithMessage("A product can only appear once in an order.");
        RuleForEach(command => command.Items).ChildRules(line =>
        {
            line.RuleFor(item => item.ProductId).NotEmpty();
            line.RuleFor(item => item.Quantity).GreaterThan(0).LessThanOrEqualTo(10000);
        });
        RuleFor(command => command.Channel).IsInEnum();
        RuleFor(command => command.PaymentMethod).IsInEnum();
        RuleFor(command => command.IdempotencyKey).MaximumLength(100);
        RuleFor(command => command.CustomerName).MaximumLength(150);
        RuleFor(command => command.CustomerPhone).MaximumLength(30);
        RuleFor(command => command.DeliveryAddress).MaximumLength(500);
        When(command => command.Channel == Domain.Enums.OrderChannel.Online, () =>
        {
            RuleFor(command => command.CustomerName).NotEmpty();
            RuleFor(command => command.CustomerPhone).NotEmpty();
            RuleFor(command => command.DeliveryAddress).NotEmpty();
        });
        When(command => command.Channel == Domain.Enums.OrderChannel.Pos, () =>
        {
            RuleFor(command => command.IdempotencyKey).NotEmpty();
        });
    }
}

public sealed class TransitionOrderValidator : AbstractValidator<TransitionOrderCommand>
{
    public TransitionOrderValidator()
    {
        RuleFor(command => command.OrderId).NotEmpty();
        RuleFor(command => command.NextStatus).IsInEnum();
    }
}

public sealed class CancelOrderValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderValidator()
    {
        RuleFor(command => command.OrderId).NotEmpty();
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(1000);
    }
}

public sealed class GetOrdersValidator : AbstractValidator<GetOrdersQuery>
{
    public GetOrdersValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, PaginationParams.MaximumPageSize);
        RuleFor(query => query.Search).MaximumLength(100);
        RuleFor(query => query.SortBy).Must(value => value is "createdAt" or "orderCode" or "totalAmount" or "status");
        RuleFor(query => query.SortDirection).Must(value => value is "asc" or "desc");
        RuleFor(query => query.ToDate)
            .Must((query, toDate) => toDate is null || query.FromDate is null || toDate >= query.FromDate)
            .WithMessage("ToDate must be on or after FromDate.");
    }
}

public sealed class GetOrderByIdValidator : AbstractValidator<GetOrderByIdQuery>
{
    public GetOrderByIdValidator()
    {
        RuleFor(query => query.Id).NotEmpty();
    }
}
