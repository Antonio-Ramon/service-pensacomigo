namespace PensaComigo.Application.Comentarios.Listar;

public record ComentarioListaResponse(
    Guid Id,
    string Autor,
    string Conteudo,
    DateTime DataCriacao,
    bool Aprovado,
    string? AutorImagemUrl,
    bool EhAutorDoPost,
    IReadOnlyList<RespostaResponse> Respostas);

public record RespostaResponse(
    Guid Id,
    string Autor,
    string Conteudo,
    DateTime DataCriacao,
    bool Aprovado,
    string? AutorImagemUrl,
    bool EhAutorDoPost);
