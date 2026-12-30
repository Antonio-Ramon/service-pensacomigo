using FluentValidation;
using PensaComigo.Application.Common;

namespace PensaComigo.Application.Tags.Criar;

public class CriarTagCommandValidator : AbstractValidator<CriarTagCommand>
{
    public CriarTagCommandValidator()
    {
        RuleFor(c => c.Nome)
            .NotEmpty().WithMessage("O nome da tag é obrigatório.")
            .MaximumLength(50).WithMessage("O nome da tag tem no máximo 50 caracteres.")
            .Must(t => string.IsNullOrWhiteSpace(t) || GeradorSlug.TemSlug(t))
            .WithMessage("O nome da tag precisa ter pelo menos uma letra de A a Z ou um número.");
    }
}
