using MediatR;
using Microsoft.AspNetCore.SignalR;
using PensaComigo.Application.Comentarios;
using PensaComigo.Application.Curtidas;
using PensaComigo.Application.Posts;

namespace PensaComigo.Web.Realtime;

public class ComentarioCriadoHandler(IHubContext<TempoRealHub> hub)
    : INotificationHandler<ComentarioCriado>
{
    public Task Handle(ComentarioCriado evento, CancellationToken ct) =>
        hub.Clients.Group(TempoRealHub.Grupo(evento.Comentario.PostId))
                   .SendAsync("ComentarioCriado", evento.Comentario, ct);
}

public class CurtidasAtualizadasHandler(IHubContext<TempoRealHub> hub)
    : INotificationHandler<CurtidasAtualizadas>
{
    public Task Handle(CurtidasAtualizadas evento, CancellationToken ct) =>
        hub.Clients.Group(TempoRealHub.Grupo(evento.PostId))
                   .SendAsync("CurtidasAtualizadas", evento.Qtd, ct);
}

public class PostVisualizadoHandler(IHubContext<TempoRealHub> hub)
    : INotificationHandler<PostVisualizado>
{
    public Task Handle(PostVisualizado evento, CancellationToken ct) =>
        hub.Clients.Group(TempoRealHub.Grupo(evento.PostId))
                   .SendAsync("PostVisualizado", evento.Qtd, ct);
}

public class PostPublicadoHandler(IHubContext<TempoRealHub> hub)
    : INotificationHandler<PostPublicado>
{
    public Task Handle(PostPublicado evento, CancellationToken ct) =>
        hub.Clients.All.SendAsync("PostPublicado", evento.Slug, ct);
}

public class PostRemovidoHandler(IHubContext<TempoRealHub> hub)
    : INotificationHandler<PostRemovido>
{
    public Task Handle(PostRemovido evento, CancellationToken ct) =>
        hub.Clients.All.SendAsync("PostRemovido", evento.Slug, ct);
}
