using MediatR;
using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Comentarios.Moderar;

public record ModerarComentarioCommand(Guid Id, bool Aprovado) : ICommand<Unit>;
