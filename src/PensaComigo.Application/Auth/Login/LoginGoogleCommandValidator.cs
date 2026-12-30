using FluentValidation;

namespace PensaComigo.Application.Auth.Login;

public class LoginGoogleCommandValidator : AbstractValidator<LoginGoogleCommand>
{
    public LoginGoogleCommandValidator()
    {
        RuleFor(c => c.IdToken)
            .NotEmpty().WithMessage("O token do Google é obrigatório.");
    }
}
