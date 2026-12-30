using MediatR;
using PensaComigo.Application.Behaviors;
using PensaComigo.Application.Messaging;
using PensaComigo.Application.Posts;
using PensaComigo.Application.Posts.Deletar;
using PensaComigo.Application.Posts.Editar;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Enums;
using PensaComigo.Domain.Fluxos;
using PensaComigo.Domain.Repositories;
using PensaComigo.UnitTests.Fakes;

namespace PensaComigo.UnitTests.Formal;

/// <summary>
/// Dois pedidos do autor ao mesmo tempo (duas abas) mais o relógio vencendo a data, sobre os handlers de
/// verdade, que executam <c>FluxoDoPost</c>. Regras: o post termina num dos <see cref="Inicios"/> ou
/// deletado, e o feed avisado concorda com o status. No desenho com versão, todo início leva a
/// outro início, então o resultado vale para qualquer quantidade de rodadas.
/// Limites do modelo em <c>docs/verificacao-formal.md</c>.
/// </summary>
public class PostFormalTests
{
    private static readonly Guid Autor = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTime Agora = new RelogioFake().Agora;
    private static readonly DateTime Ontem = Agora.AddDays(-1);
    private static readonly DateTime Amanha = Agora.AddDays(1);

    private static readonly string[] Pedidos = ["rascunho", "agendar", "publicar", "deletar"];

    /// <summary>Todas as combinações de status e data (relativa a agora) que um post pode ter.</summary>
    private static readonly (StatusPost Status, DateTime? Data)[] Inicios =
    [
        (StatusPost.Rascunho, null),
        (StatusPost.Rascunho, Ontem),
        (StatusPost.Rascunho, Amanha),
        (StatusPost.Agendado, Ontem),
        (StatusPost.Agendado, Amanha),
        (StatusPost.Publicado, Ontem),
    ];

    [Fact]
    public void Sem_token_o_post_erra_nestas_corridas() =>
        Assert.Equal(
        [
            "[Rascunho sem data] agendar + publicar: feed avisado de publicado, termina fora do ar",
            "[Rascunho com data passada] agendar + publicar: termina Publicado com data futura",
            "[Rascunho com data passada] agendar + publicar: feed avisado de publicado, termina fora do ar",
            "[Rascunho com data futura] rascunho + agendar: termina Agendado sem data",
            "[Rascunho com data futura] rascunho + publicar: termina Publicado sem data",
            "[Rascunho com data futura] agendar + publicar: feed avisado de publicado, termina fora do ar",
            "[Rascunho com data futura] agendar + publicar: termina Publicado com data futura",
            "[Agendado com data passada] rascunho + publicar: feed avisado de removido, termina publicado",
            "[Agendado com data passada] agendar + publicar: termina Publicado com data futura",
            "[Agendado com data futura] rascunho + publicar: feed avisado de publicado, termina fora do ar",
            "[Agendado com data futura] rascunho + publicar: termina Publicado sem data",
            "[Agendado com data futura] agendar + publicar: termina Publicado com data futura",
        ], Achados(comVersao: false));

    [Fact]
    public void Com_token_acerta_em_todas_as_ordens() => Assert.Empty(Achados(comVersao: true));

    private static List<string> Achados(bool comVersao) =>
    [
        // Com e sem o relógio: se a data sempre vencesse, uma data futura errada nunca chegaria ao fim.
        .. (from inicio in Inicios
            from i in Enumerable.Range(0, Pedidos.Length)
            from segundo in Pedidos.Skip(i)
            from vence in new[] { false, true }
            from erro in Explorar(inicio, comVersao, vence, Pedidos[i], segundo).Violacoes.Keys
            select $"[{Descrever(inicio.Status, inicio.Data, Agora)}] {Pedidos[i]} + {segundo}: {erro}").Distinct(),
    ];

    private static Exploracao Explorar((StatusPost, DateTime?) inicio, bool comVersao, bool vence, params string[] pedidos) =>
        Agenda.Explorar(agenda =>
        {
            var banco = new Banco(agenda, comVersao, inicio);
            var atores = pedidos.Select(p => (p, (Func<Task>)(() => AtenderAsync(banco, p)))).ToList();
            if (vence) atores.Add(("relógio", () => VencerAsync(banco)));
            return new(atores, banco.Conferir);
        });

    private static async Task VencerAsync(Banco banco)
    {
        await banco.Agenda.Passo("passa da data");
        banco.PassarDaData(Amanha.AddDays(1));
    }

    private static async Task AtenderAsync(Banco banco, string pedido)
    {
        var sessao = new Sessao(banco);
        var fila = new FilaDeEventos();
        if (pedido == "deletar")
            await Comando(new DeletarPostCommand(Banco.Id, Autor), new DeletarPostCommandHandler(sessao, fila, banco.Relogio), sessao);
        else
            await Comando(Editar(pedido), new EditarPostCommandHandler(sessao, new SemTagsFake(), null!, fila, banco.Relogio), sessao);

        // Só chega aqui com o commit feito, como no DespachoDeEventosBehavior.
        foreach (var evento in fila.Drenar()) banco.NoFeed = evento is PostPublicado;
    }

    private static EditarPostCommand Editar(string pedido) => new(
        Banco.Id, Autor, "Meditar", null, "capa.webp", [], [],
        pedido switch { "rascunho" => StatusPost.Rascunho, "agendar" => StatusPost.Agendado, _ => StatusPost.Publicado },
        [], null, pedido == "agendar" ? Amanha.AddDays(2) : null);

    private static Task<R> Comando<T, R>(T comando, IRequestHandler<T, R> handler, IUnitOfWork uow) where T : IRequest<R> =>
        new UnitOfWorkBehavior<T, R>(uow).Handle(comando, ct => handler.Handle(comando, ct), default);

    private static string Descrever(StatusPost status, DateTime? data, DateTime agora) =>
        $"{status} {(data is null ? "sem data" : data <= agora ? "com data passada" : "com data futura")}";

    private sealed class Banco(Agenda agenda, bool comVersao, (StatusPost Status, DateTime? Data) inicio)
    {
        public static readonly Guid Id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        public Agenda Agenda => agenda;
        public bool ComVersao => comVersao;
        public RelogioFake Relogio { get; } = new();

        /// <summary>null = a linha não existe mais.</summary>
        public (StatusPost Status, DateTime? Data, int Versao)? Linha { get; set; } = (inicio.Status, inicio.Data, 0);

        /// <summary>O que o último anúncio disse a quem está com o feed aberto.</summary>
        public bool NoFeed { get; set; } = NoAr(inicio.Status, inicio.Data, Agora);

        public bool EntrouPeloRelogioSemAviso { get; private set; }

        public void PassarDaData(DateTime para)
        {
            var antes = Linha is { } a && NoAr(a.Status, a.Data, Relogio.Agora);
            Relogio.Agora = para;
            EntrouPeloRelogioSemAviso = !antes && Linha is { } d && NoAr(d.Status, d.Data, para);
        }

        private static bool NoAr(StatusPost status, DateTime? data, DateTime agora) =>
            FluxoDoPost.EstaNoAr(FluxoDoPost.EstadoDe(new Post { Status = status, DataPublicacao = data }, agora));

        public string? Conferir()
        {
            var estado = Linha is { } l ? Descrever(l.Status, l.Data, Relogio.Agora) : "deletado";
            if (Linha is not null && Inicios.All(i => Descrever(i.Status, i.Data, Agora) != estado)) return $"termina {estado}";
            var entrouPeloRelogio = EntrouPeloRelogioSemAviso || (Linha is { Status: StatusPost.Agendado } a && a.Data <= Relogio.Agora && !NoFeed);
            var publicado = Linha?.Status == StatusPost.Publicado;
            return entrouPeloRelogio || NoFeed == publicado ? null : $"feed avisado de {(NoFeed ? "publicado" : "removido")}, termina {(publicado ? "publicado" : "fora do ar")}";
        }
    }

    /// <summary>Uma requisição: o DbContext dela, com a fotografia do que leu.</summary>
    private sealed class Sessao(Banco banco) : PostRepositorioFake, IPostRepository, IUnitOfWork
    {
        private Post? _post;
        private (StatusPost Status, DateTime? Data, int Versao) _lido;
        private bool _apagar;

        public new Task<Post?> ObterPorIdAsync(Guid id, CancellationToken ct = default) => LerAsync();
        public new Task<Post?> ObterParaEdicaoAsync(Guid id, CancellationToken ct = default) => LerAsync();
        public new void Remover(Post p) => _apagar = true;

        private async Task<Post?> LerAsync()
        {
            await banco.Agenda.Passo("lê o post");
            if (banco.Linha is not { } linha) throw new ConflitoNoBancoException("não achou o post (404)");
            _lido = linha;
            _post = new Post
            {
                Id = Banco.Id,
                AutorId = Autor,
                Slug = "meditar",
                Status = linha.Status,
                DataPublicacao = linha.Data,
                Autor = new Usuario { Id = Autor, Nome = "Autor" },
            };

            // O handler lê a hora depois de ler o post: entre os dois cabe outro pedido.
            await banco.Agenda.Passo("olha a hora");
            return _post;
        }

        public async Task<int> CommitAsync(CancellationToken ct = default)
        {
            await banco.Agenda.Passo("commit");
            if (banco.Linha is not { } atual) throw new ConflitoNoBancoException("o post já sumiu");
            if (banco.ComVersao && atual.Versao != _lido.Versao) throw new ConflitoNoBancoException("o post mudou depois de lido");

            // UPDATE só das colunas que mudaram em relação à leitura, como o change tracker do EF.
            banco.Linha = _apagar ? null : (
                _post!.Status != _lido.Status ? _post.Status : atual.Status,
                _post.DataPublicacao != _lido.Data ? _post.DataPublicacao : atual.Data,
                atual.Versao + 1);
            return 1;
        }
    }
}
