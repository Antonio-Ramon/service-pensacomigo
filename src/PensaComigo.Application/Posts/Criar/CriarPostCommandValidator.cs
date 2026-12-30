using FluentValidation;
using PensaComigo.Domain.Enums;

namespace PensaComigo.Application.Posts.Criar;

public class CriarPostCommandValidator : PostEscritaValidator<CriarPostCommand>
{
    public CriarPostCommandValidator(TimeProvider relogio)
    {
        RuleFor(c => c.DataPublicacao)
            .NotNull().WithMessage("Post agendado exige DataPublicacao.")
            .GreaterThan(_ => relogio.GetUtcNow().UtcDateTime).WithMessage("DataPublicacao do agendamento precisa ser futura.")
            .When(c => c.Status == StatusPost.Agendado);
    }
}
