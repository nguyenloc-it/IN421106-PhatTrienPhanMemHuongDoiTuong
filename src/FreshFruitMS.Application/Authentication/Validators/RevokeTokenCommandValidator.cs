using FluentValidation;
using FreshFruitMS.Application.Authentication.Commands;

namespace FreshFruitMS.Application.Authentication.Validators;

public sealed class RevokeTokenCommandValidator : AbstractValidator<RevokeTokenCommand>
{
    public RevokeTokenCommandValidator()
    {
        RuleFor(command => command.RefreshToken)
            .NotEmpty()
            .MaximumLength(512);
    }
}
