using FluentValidation;
using FreshFruitMS.Application.Authentication.Commands;

namespace FreshFruitMS.Application.Authentication.Validators;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(command => command.RefreshToken)
            .NotEmpty()
            .MaximumLength(512);
    }
}
