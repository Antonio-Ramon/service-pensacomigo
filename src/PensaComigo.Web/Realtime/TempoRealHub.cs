using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PensaComigo.Web.Realtime;

[AllowAnonymous]
public class TempoRealHub : Hub
{
    public Task Entrar(Guid postId) => Groups.AddToGroupAsync(Context.ConnectionId, Grupo(postId));

    public Task Sair(Guid postId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, Grupo(postId));

    public static string Grupo(Guid postId) => $"post:{postId}";
}
