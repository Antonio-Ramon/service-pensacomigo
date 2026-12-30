using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Posts.Obter;

public record ObterPostQuery(Guid Id, Guid AutorId) : IQuery<PostDetalheResponse>;
