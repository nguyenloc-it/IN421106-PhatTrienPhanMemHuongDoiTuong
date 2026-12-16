using FluentValidation;

namespace FreshFruitMS.Application.Authentication.Validators;

public sealed class LoginCommandValidator : AbstractValidator<Commands.LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Username)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(command => command.Password)
            .NotEmpty()
            .MaximumLength(72);
    }
}
