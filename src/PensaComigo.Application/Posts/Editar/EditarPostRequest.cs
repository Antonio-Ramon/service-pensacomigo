using PensaComigo.Domain.Enums;
using PensaComigo.Domain.ValueObjects;

namespace PensaComigo.Application.Posts.Editar;

public record EditarPostRequest(
    string Titulo,
    string ImagemCapa,
    List<Guid> TagIds,
    List<Bloco> Conteudo,
    StatusPost Status = StatusPost.Publicado,
    string? Dek = null,
    List<Mood>? Moods = null,
    Guid? EtapaId = null,
    DateTime? DataPublicacao = null);
