using MediatR;
using PensaComigo.Application.Common;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Domain.Fluxos;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Application.Posts.Criar;

public class CriarPostCommandHandler(
    IPostRepository posts, ITagRepository tags, IEtapaRepository etapas, FilaDeEventos eventos, TimeProvider relogio)
    : IRequestHandler<CriarPostCommand, PostResponse>
{
    public async Task<PostResponse> Handle(CriarPostCommand cmd, CancellationToken ct)
    {
        var slugBase = GeradorSlug.Gerar(cmd.Titulo);
        var slug = GeradorSlug.ResolverColisao(slugBase, await posts.ListarSlugsComPrefixoAsync(slugBase, ct));

        var vinculadas = await tags.ObterPorIdsAsync(cmd.TagIds, ct);
        var faltando = cmd.TagIds.Except(vinculadas.Select(t => t.Id)).ToList();
        if (faltando.Count > 0)
            throw new NaoEncontradoException("Tag", string.Join(", ", faltando));

        if (cmd.EtapaId is Guid etapaId && !await etapas.ExistePorIdAsync(etapaId, ct))
            throw new NaoEncontradoException("Etapa", etapaId);

        SanitizadorHtml.SanitizarBlocos(cmd.Conteudo);

        var transicao = FluxoDoPost.Transitar(null, FluxoDoPost.AoSalvarComo(cmd.Status));

        var post = new Post
        {
            Id = Guid.NewGuid(),
            Titulo = cmd.Titulo.Trim(),
            Dek = string.IsNullOrWhiteSpace(cmd.Dek) ? null : cmd.Dek.Trim(),
            Slug = slug,
            ImagemCapa = cmd.ImagemCapa,
            Conteudo = [.. cmd.Conteudo.OrderBy(b => b.Ordem)],
            TempoLeitura = CalculadoraTempoLeitura.Calcular(cmd.Conteudo),
            AutorId = cmd.AutorId,
            Tags = vinculadas,
            Moods = [.. cmd.Moods.Distinct()],
            EtapaId = cmd.EtapaId,
            Status = FluxoDoPost.StatusDe(transicao.Para!.Value),
            DataPublicacao = FluxoDoPost.DataAposSalvar(
                transicao.Evento, atual: null, primeira: null, cmd.DataPublicacao, relogio.GetUtcNow().UtcDateTime),
        };

        await posts.AdicionarAsync(post, ct);

        eventos.Anunciar(transicao.Anuncio, post);

        return new PostResponse(post.Id, post.Titulo, post.Slug, post.TempoLeitura);
    }
}
