using FluentValidation;
using FluentValidation.Results;
using MediatR;
using PensaComigo.Application.Common;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Domain.Fluxos;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Application.Posts.Editar;

/// <summary>Slug não entra: congelou na criação.</summary>
public class EditarPostCommandHandler(
    IPostRepository posts, ITagRepository tags, IEtapaRepository etapas, FilaDeEventos eventos, TimeProvider relogio)
    : IRequestHandler<EditarPostCommand, PostResponse>
{
    public async Task<PostResponse> Handle(EditarPostCommand cmd, CancellationToken ct)
    {
        var post = await posts.ObterParaEdicaoAsync(cmd.Id, ct);

        // Não é dono → 404, não 403: responder "existe, mas não é seu" já vaza o acervo alheio.
        if (post is null || post.AutorId != cmd.AutorId)
            throw new NaoEncontradoException("Post", cmd.Id.ToString());

        var vinculadas = await tags.ObterPorIdsAsync(cmd.TagIds, ct);
        var faltando = cmd.TagIds.Except(vinculadas.Select(t => t.Id)).ToList();
        if (faltando.Count > 0)
            throw new NaoEncontradoException("Tag", string.Join(", ", faltando));

        if (cmd.EtapaId is Guid etapaId && !await etapas.ExistePorIdAsync(etapaId, ct))
            throw new NaoEncontradoException("Etapa", etapaId);

        var agora = relogio.GetUtcNow().UtcDateTime;
        var de = FluxoDoPost.EstadoDe(post, agora);
        var transicao = FluxoDoPost.Transitar(de, FluxoDoPost.AoEditar(de, cmd.Status,
            FluxoDoPost.DataExibida(post.Status, post.DataPublicacao, post.DataPrimeiraPublicacao, agora), cmd.DataPublicacao));
        if (transicao.Evento == EventoPost.Agendar && !(cmd.DataPublicacao > agora))
            throw new ValidationException([new ValidationFailure(nameof(cmd.DataPublicacao), cmd.DataPublicacao is null
                ? "Post agendado exige DataPublicacao."
                : "DataPublicacao do agendamento precisa ser futura.")]);

        // Fronteira de confiança: HTML dos blocos Texto passa pela whitelist antes de persistir.
        SanitizadorHtml.SanitizarBlocos(cmd.Conteudo);

        post.Titulo = cmd.Titulo.Trim();
        post.Dek = string.IsNullOrWhiteSpace(cmd.Dek) ? null : cmd.Dek.Trim();
        post.ImagemCapa = cmd.ImagemCapa;
        post.Conteudo = [.. cmd.Conteudo.OrderBy(b => b.Ordem)];
        post.TempoLeitura = CalculadoraTempoLeitura.Calcular(cmd.Conteudo);
        post.Moods = [.. cmd.Moods.Distinct()];
        post.EtapaId = cmd.EtapaId;

        post.DataAtualizacao = agora;

        post.Status = FluxoDoPost.StatusDe(transicao.Para!.Value);
        post.RegistrarPrimeiraPublicacao(FluxoDoPost.PrimeiraPublicacao(de, post.DataPublicacao, agora));
        post.DataPublicacao = FluxoDoPost.DataAposSalvar(
            transicao.Evento, post.DataPublicacao, post.DataPrimeiraPublicacao, cmd.DataPublicacao, agora);

        post.Tags = vinculadas;

        // Despublicar some do feed tanto quanto deletar — para quem está olhando, é o mesmo fato.
        eventos.Anunciar(transicao.Anuncio, post);

        return new PostResponse(post.Id, post.Titulo, post.Slug, post.TempoLeitura);
    }
}
