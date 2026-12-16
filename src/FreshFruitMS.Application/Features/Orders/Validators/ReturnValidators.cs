using FluentValidation;
using FreshFruitMS.Application.Features.Orders.Commands;

namespace FreshFruitMS.Application.Features.Orders.Validators;

public sealed class CreateOrderReturnValidator : AbstractValidator<CreateOrderReturnCommand>
{
    public CreateOrderReturnValidator()
    {
        RuleFor(command => command.OrderId).NotEmpty();
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(1000);
        RuleFor(command => command.Items)
            .NotNull()
            .NotEmpty()
            .Must(items => items is not null && items.Count <= 100);
        RuleFor(command => command.Items)
            .Must(items => items is null ||
                           items.Select(item => (item.OrderItemId, item.BatchId)).Distinct().Count() == items.Count)
            .WithMessage("A returned order line and batch can only appear once.");
        RuleForEach(command => command.Items).ChildRules(line =>
        {
            line.RuleFor(item => item.OrderItemId).NotEmpty();
            line.RuleFor(item => item.BatchId).NotEmpty();
            line.RuleFor(item => item.Quantity).GreaterThan(0).LessThanOrEqualTo(10000);
            line.RuleFor(item => item.Condition).IsInEnum();
            line.RuleFor(item => item.Note).MaximumLength(500);
        });
    }
}

public sealed class ReviewOrderReturnValidator : AbstractValidator<ReviewOrderReturnCommand>
{
    public ReviewOrderReturnValidator()
    {
        RuleFor(command => command.ReturnRequestId).NotEmpty();
    }
}
