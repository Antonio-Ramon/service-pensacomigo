using MediatR;
using PensaComigo.Application.Messaging;
using PensaComigo.Application.Tags;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Domain.Fluxos;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Application.Posts.Abrir;

public class AbrirPostCommandHandler(IPostRepository posts, FilaDeEventos eventos, TimeProvider relogio)
    : IRequestHandler<AbrirPostCommand, PostDetalheResponse>
{
    public async Task<PostDetalheResponse> Handle(AbrirPostCommand cmd, CancellationToken ct)
    {
        var post = await posts.ObterPorSlugAsync(cmd.Slug, ct);

        if (post is null || !FluxoDoPost.EstaNoAr(FluxoDoPost.EstadoDe(post, relogio.GetUtcNow().UtcDateTime)))
            throw new NaoEncontradoException("Post", cmd.Slug);

        await posts.IncrementarVisualizacoesAsync(post.Id, ct);

        eventos.Adicionar(new PostVisualizado(post.Id, post.QtdVisualizacoes + 1));

        return new PostDetalheResponse(
            post.Id, post.Titulo, post.Dek, post.Slug, post.ImagemCapa,
            post.Conteudo.OrderBy(b => b.Ordem).ToList(),
            post.TempoLeitura, post.QtdCurtidas, post.QtdVisualizacoes + 1,
            post.DataCriacao, post.DataAtualizacao,
            new AutorResponse(post.Autor.Id, post.Autor.Nome, post.Autor.ImagemUrl, post.Autor.Bio),
            post.Tags.Select(t => new TagResponse(t.Id, t.Nome, t.Slug)).ToList(),
            post.Status,
            FluxoDoPost.DataExibida(post.Status, post.DataPublicacao, post.DataPrimeiraPublicacao, relogio.GetUtcNow().UtcDateTime),
            post.Moods,
            post.Etapa is null ? null : Etapas.EtapaResponse.De(post.Etapa));
    }
}
