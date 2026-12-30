using MediatR;

namespace PensaComigo.Application.Curtidas;

public record CurtidasAtualizadas(Guid PostId, int Qtd) : INotification;
