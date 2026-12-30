using PensaComigo.Domain.Enums;
using PensaComigo.Domain.ValueObjects;

namespace PensaComigo.Application.Posts;

public interface IPostEscrita
{
    string Titulo { get; }
    string? Dek { get; }
    string ImagemCapa { get; }
    List<Guid> TagIds { get; }
    List<Bloco> Conteudo { get; }
    StatusPost Status { get; }
    List<Mood> Moods { get; }
    Guid? EtapaId { get; }

    DateTime? DataPublicacao { get; }
}
