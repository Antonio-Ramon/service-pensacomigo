using MediatR;
using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Comentarios.Moderar;

public record DeletarComentarioCommand(Guid Id) : ICommand<Unit>;
