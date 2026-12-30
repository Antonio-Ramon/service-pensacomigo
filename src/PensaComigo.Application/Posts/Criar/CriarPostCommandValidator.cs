using FluentValidation;
using PensaComigo.Domain.Enums;

namespace PensaComigo.Application.Posts.Criar;

/// <summary>Só fecha o genérico — as regras vivem no <see cref="PostEscritaValidator{T}"/>.</summary>
public class CriarPostCommandValidator : PostEscritaValidator<CriarPostCommand>
{
    public CriarPostCommandValidator(TimeProvider relogio)
    {
        // Agendar sem data (ou com data passada) é um post que nunca entra no ar.
        RuleFor(c => c.DataPublicacao)
            .NotNull().WithMessage("Post agendado exige DataPublicacao.")
            .GreaterThan(_ => relogio.GetUtcNow().UtcDateTime).WithMessage("DataPublicacao do agendamento precisa ser futura.")
            .When(c => c.Status == StatusPost.Agendado);
    }
}
