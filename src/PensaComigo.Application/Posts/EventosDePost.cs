using MediatR;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Fluxos;

namespace PensaComigo.Application.Posts;

public record PostVisualizado(Guid PostId, int Qtd) : INotification;

public record PostPublicado(Guid PostId, string Slug) : INotification;

public record PostRemovido(Guid PostId, string Slug) : INotification;

internal static class AnuncioDePost
{
    public static void Anunciar(this FilaDeEventos eventos, AnuncioPost anuncio, Post post)
    {
        if (anuncio == AnuncioPost.PostPublicado) eventos.Adicionar(new PostPublicado(post.Id, post.Slug));
        if (anuncio == AnuncioPost.PostRemovido) eventos.Adicionar(new PostRemovido(post.Id, post.Slug));
    }
}
