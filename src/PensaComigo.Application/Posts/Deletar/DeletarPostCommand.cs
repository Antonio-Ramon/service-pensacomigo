using MediatR;
using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Posts.Deletar;

public record DeletarPostCommand(Guid Id, Guid AutorId) : ICommand<Unit>;
