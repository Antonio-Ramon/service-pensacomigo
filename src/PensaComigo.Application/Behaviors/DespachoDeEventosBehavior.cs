using MediatR;
using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Behaviors;

public class DespachoDeEventosBehavior<TRequest, TResponse>(FilaDeEventos fila, IPublisher publisher)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var resposta = await next(ct);

        foreach (var evento in fila.Drenar())
            await publisher.Publish(evento, ct);

        return resposta;
    }
}
