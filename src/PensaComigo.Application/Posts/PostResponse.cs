namespace PensaComigo.Application.Posts;

public record PostResponse(Guid Id, string Titulo, string Slug, int TempoLeitura);
