using FluentValidation;

namespace PensaComigo.Application.Imagens.Enviar;

public class EnviarImagemCommandValidator : AbstractValidator<EnviarImagemCommand>
{
    public EnviarImagemCommandValidator()
    {
        RuleFor(c => c.NomeArquivo)
            .NotEmpty().WithMessage("O arquivo é obrigatório.")
            .Must(nome => ImagensPermitidas.Tipos.ContainsKey(Path.GetExtension(nome).ToLowerInvariant()))
            .WithMessage($"A imagem precisa ser {string.Join(", ", ImagensPermitidas.Tipos.Keys)}.");

        RuleFor(c => c.Tamanho)
            .GreaterThan(0).WithMessage("O arquivo está vazio.")
            .LessThanOrEqualTo(ImagensPermitidas.TamanhoMaximoBytes)
            .WithMessage($"A imagem tem no máximo {ImagensPermitidas.TamanhoMaximoBytes / 1024 / 1024} MB.");
    }
}
