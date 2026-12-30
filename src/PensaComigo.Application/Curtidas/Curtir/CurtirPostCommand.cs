using MediatR;
using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Curtidas.Curtir;

public record CurtirPostCommand(Guid PostId, string Visitante) : ICommand<Unit>;
