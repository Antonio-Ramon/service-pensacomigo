using PensaComigo.Domain.Enums;
using PensaComigo.Domain.ValueObjects;

namespace PensaComigo.Application.Posts.Criar;

public record CriarPostRequest(
    string Titulo,
    string ImagemCapa,
    List<Guid> TagIds,
    List<Bloco> Conteudo,
    StatusPost Status = StatusPost.Publicado,
    string? Dek = null,
    List<Mood>? Moods = null,
    Guid? EtapaId = null,
    DateTime? DataPublicacao = null);
