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

        // Rascunho (e agendado ainda futuro) não existe para o público: 404, mesma
        // semântica de "não é seu". Agendado vencido está no ar — sem job, resolvido aqui.
        if (post is null || !FluxoDoPost.EstaNoAr(FluxoDoPost.EstadoDe(post, relogio.GetUtcNow().UtcDateTime)))
            throw new NaoEncontradoException("Post", cmd.Slug);

        // O UPDATE é atômico no banco (ver repo), então o valor que devolvemos é o de antes + 1.
        // ponytail: incremento cru, sem dedup por visitante — se virar métrica séria, deduplicar
        // por viewer_hash como nos likes.
        await posts.IncrementarVisualizacoesAsync(post.Id, ct);

        // O número sai de graça: é o mesmo que já vai na resposta. Quem acabou de abrir ainda
        // não está no grupo (entra depois, pelo Entrar), então recebe o valor pelo corpo do GET
        // e os próximos pelo WebSocket.
        // ponytail: 1 mensagem por leitor que abre. Post viral vira metralhadora no grupo —
        // se incomodar, agregar num BackgroundService com PeriodicTimer e empurrar de N em N.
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
