namespace PensaComigo.Application.Comentarios;

public record ComentarioResponse(Guid Id, Guid PostId, Guid? ParentId, string Autor, string Conteudo, bool Aprovado);
