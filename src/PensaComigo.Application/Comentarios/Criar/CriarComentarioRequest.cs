namespace PensaComigo.Application.Comentarios.Criar;

public record CriarComentarioRequest(Guid? ParentId, string? Autor, string Conteudo);
