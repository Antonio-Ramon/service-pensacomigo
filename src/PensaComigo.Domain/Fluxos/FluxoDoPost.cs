using System.Linq.Expressions;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Enums;
using PensaComigo.Domain.Exceptions;

namespace PensaComigo.Domain.Fluxos;

public enum EstadoPost { Rascunho, Agendado, AgendadoVencido, Publicado }

public enum EventoPost { SalvarRascunho, Agendar, ManterAgendamento, Publicar, Deletar, VencerData }

public enum AnuncioPost { Nenhum, PostPublicado, PostRemovido }

public sealed record TransicaoPost(EstadoPost? De, EventoPost Evento, EstadoPost? Para, AnuncioPost Anuncio);

public static class FluxoDoPost
{
    public static readonly IReadOnlyList<TransicaoPost> Transicoes =
    [
        new(null, EventoPost.SalvarRascunho, EstadoPost.Rascunho, AnuncioPost.Nenhum),
        new(null, EventoPost.Agendar, EstadoPost.Agendado, AnuncioPost.Nenhum),
        new(null, EventoPost.Publicar, EstadoPost.Publicado, AnuncioPost.PostPublicado),

        new(EstadoPost.Rascunho, EventoPost.SalvarRascunho, EstadoPost.Rascunho, AnuncioPost.Nenhum),
        new(EstadoPost.Rascunho, EventoPost.Agendar, EstadoPost.Agendado, AnuncioPost.Nenhum),
        new(EstadoPost.Rascunho, EventoPost.Publicar, EstadoPost.Publicado, AnuncioPost.PostPublicado),
        new(EstadoPost.Rascunho, EventoPost.Deletar, null, AnuncioPost.PostRemovido),

        new(EstadoPost.Agendado, EventoPost.SalvarRascunho, EstadoPost.Rascunho, AnuncioPost.Nenhum),
        new(EstadoPost.Agendado, EventoPost.Agendar, EstadoPost.Agendado, AnuncioPost.Nenhum),
        new(EstadoPost.Agendado, EventoPost.Publicar, EstadoPost.Publicado, AnuncioPost.PostPublicado),
        new(EstadoPost.Agendado, EventoPost.Deletar, null, AnuncioPost.PostRemovido),
        new(EstadoPost.Agendado, EventoPost.VencerData, EstadoPost.AgendadoVencido, AnuncioPost.Nenhum),

        new(EstadoPost.AgendadoVencido, EventoPost.SalvarRascunho, EstadoPost.Rascunho, AnuncioPost.PostRemovido),
        new(EstadoPost.AgendadoVencido, EventoPost.Agendar, EstadoPost.Agendado, AnuncioPost.PostRemovido),
        new(EstadoPost.AgendadoVencido, EventoPost.ManterAgendamento, EstadoPost.AgendadoVencido, AnuncioPost.Nenhum),
        new(EstadoPost.AgendadoVencido, EventoPost.Publicar, EstadoPost.Publicado, AnuncioPost.Nenhum),
        new(EstadoPost.AgendadoVencido, EventoPost.Deletar, null, AnuncioPost.PostRemovido),

        new(EstadoPost.Publicado, EventoPost.SalvarRascunho, EstadoPost.Rascunho, AnuncioPost.PostRemovido),
        new(EstadoPost.Publicado, EventoPost.Agendar, EstadoPost.Agendado, AnuncioPost.PostRemovido),
        new(EstadoPost.Publicado, EventoPost.Publicar, EstadoPost.Publicado, AnuncioPost.Nenhum),
        new(EstadoPost.Publicado, EventoPost.Deletar, null, AnuncioPost.PostRemovido),
    ];

    public static TransicaoPost Transitar(EstadoPost? de, EventoPost evento) =>
        Transicoes.SingleOrDefault(t => t.De == de && t.Evento == evento)
        ?? throw new RegraDeNegocioException($"O post não aceita {evento} a partir de {de?.ToString() ?? "novo"}.");

    public static EstadoPost EstadoDe(Post post, DateTime agora) => post.Status switch
    {
        StatusPost.Publicado => EstadoPost.Publicado,
        StatusPost.Agendado when post.DataPublicacao <= agora => EstadoPost.AgendadoVencido,
        StatusPost.Agendado => EstadoPost.Agendado,
        _ => EstadoPost.Rascunho,
    };

    public static bool EstaNoAr(EstadoPost estado) => estado is EstadoPost.Publicado or EstadoPost.AgendadoVencido;

    public static Expression<Func<Post, bool>> NoAr(DateTime agora) =>
        p => p.Status == StatusPost.Publicado || (p.Status == StatusPost.Agendado && p.DataPublicacao <= agora);

    public static Expression<Func<Post, bool>> NoArOuDoAutor(DateTime agora, Guid autorId) =>
        p => p.AutorId == autorId || p.Status == StatusPost.Publicado || (p.Status == StatusPost.Agendado && p.DataPublicacao <= agora);

    public static EventoPost AoSalvarComo(StatusPost pedido) => pedido switch
    {
        StatusPost.Rascunho => EventoPost.SalvarRascunho,
        StatusPost.Agendado => EventoPost.Agendar,
        StatusPost.Publicado => EventoPost.Publicar,
        _ => throw new ArgumentOutOfRangeException(nameof(pedido), pedido, "Status inválido."),
    };

    public static EventoPost AoEditar(EstadoPost de, StatusPost pedido, DateTime? exibida, DateTime? escolhida) =>
        de == EstadoPost.AgendadoVencido && pedido == StatusPost.Agendado
            && (escolhida is null || (escolhida - exibida)?.Duration() < TimeSpan.FromSeconds(1))
                ? EventoPost.ManterAgendamento
                : AoSalvarComo(pedido);

    public static StatusPost StatusDe(EstadoPost estado) => estado switch
    {
        EstadoPost.Rascunho => StatusPost.Rascunho,
        EstadoPost.Publicado => StatusPost.Publicado,
        _ => StatusPost.Agendado,
    };

    public static DateTime? DataAposSalvar(EventoPost evento, DateTime? atual, DateTime? primeira, DateTime? escolhida, DateTime agora) => evento switch
    {
        EventoPost.SalvarRascunho => primeira,
        EventoPost.Publicar => primeira ?? agora,
        EventoPost.Agendar => escolhida,
        _ => atual,
    };

    public static DateTime? PrimeiraPublicacao(EstadoPost de, DateTime? data, DateTime agora) =>
        de != EstadoPost.Agendado && data <= agora ? data : null;

    public static DateTime? DataExibida(StatusPost status, DateTime? data, DateTime? primeira, DateTime agora) =>
        status == StatusPost.Agendado && data <= agora ? primeira ?? data : data;
}
