using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Imagens.Enviar;

public record EnviarImagemCommand(
    Guid UsuarioId,
    string NomeArquivo,
    long Tamanho,
    Stream Conteudo) : ICommand<ImagemResponse>;
