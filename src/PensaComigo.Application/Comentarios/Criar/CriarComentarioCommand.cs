using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Comentarios.Criar;

public record CriarComentarioCommand(
    Guid PostId,
    Guid? ParentId,
    string Autor,
    string Conteudo,
    string Visitante,
    Guid? UsuarioId = null) : ICommand<ComentarioResponse>;
