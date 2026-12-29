using FluentValidation;
using PensaComigo.Application.Common;

namespace PensaComigo.Application.Tags.Criar;

/// <summary>Achado pelo ValidationBehavior (Fatia 5); roda antes do handler, falha → 422.</summary>
public class CriarTagCommandValidator : AbstractValidator<CriarTagCommand>
{
    public CriarTagCommandValidator()
    {
        // O Must deixa passar texto em branco: o NotEmpty já acusa, e a mensagem não se repete.
        RuleFor(c => c.Nome)
            .NotEmpty().WithMessage("O nome da tag é obrigatório.")
            .MaximumLength(50).WithMessage("O nome da tag tem no máximo 50 caracteres.")
            .Must(t => string.IsNullOrWhiteSpace(t) || GeradorSlug.TemSlug(t))
            .WithMessage("O nome da tag precisa ter pelo menos uma letra de A a Z ou um número.");
    }
}
