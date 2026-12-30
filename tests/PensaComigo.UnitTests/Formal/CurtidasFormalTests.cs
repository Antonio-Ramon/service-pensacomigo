using MediatR;
using PensaComigo.Application.Behaviors;
using PensaComigo.Application.Curtidas.Curtir;
using PensaComigo.Application.Curtidas.Descurtir;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Repositories;
using PensaComigo.UnitTests.Fakes;

namespace PensaComigo.UnitTests.Formal;

/// <summary>
/// Os handlers e o <see cref="UnitOfWorkBehavior{TRequest,TResponse}"/> de verdade sobre um banco modelado,
/// em todas as ordens. Regra: quando todos terminam, o contador é o número de curtidas.
/// Limites do modelo em <c>docs/verificacao-formal.md</c>.
/// </summary>
public class CurtidasFormalTests
{
    private static readonly Guid PostId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly string[] Pedidos = ["curtir A", "descurtir A", "curtir B", "descurtir B"];
    private static readonly string[] Inicios = ["", "A", "B", "AB"];

    /// <summary>
    /// Achado conhecido, adiado pelo dono: mesmo visitante, dois pedidos iguais ao mesmo tempo.
    /// Corrigiu no handler? Esta lista encolhe; se ela crescer, surgiu uma corrida nova. Corrigiu só no
    /// banco? Quem avisa é <c>ContraexemplosTests</c>; atualize <see cref="Banco"/> à mão.
    /// </summary>
    [Fact]
    public void Desenho_atual_so_erra_nas_corridas_conhecidas()
    {
        // Trocar A por B não muda nada, então o primeiro pedido é sempre de A.
        var achados =
            from inicio in Inicios
            from primeiro in Pedidos.Take(2)
            from segundo in Pedidos
            from erro in Explorar(inicio, transacao: false, primeiro, segundo).Violacoes.Keys
            select $"[{inicio}] {primeiro} + {segundo}: {erro}";

        Assert.Equal(
        [
            "[] curtir A + curtir A: contador 2, curtidas 1",
            "[B] curtir A + curtir A: contador 3, curtidas 2",
            "[AB] descurtir A + descurtir A: contador 0, curtidas 1",
        ], achados);
    }

    [Fact]
    public void Contraexemplo_das_descurtidas_simultaneas() =>
        Assert.Equal(
            "1: lê a curtida > 1: ajusta o contador > 2: lê a curtida > 1: commit > "
            + "2: ajusta o contador > 2: commit > 2: a curtida já sumiu",
            Explorar("AB", transacao: false, "descurtir A", "descurtir A").Violacoes["contador 0, curtidas 1"]);

    /// <summary>
    /// Desenho candidato, o que o comentário do <see cref="CurtirPostCommandHandler"/> sugere: os mesmos
    /// handlers, com o UPDATE do contador e o commit na mesma transação.
    /// </summary>
    [Fact]
    public void Desenho_com_transacao_acerta_em_todas_as_ordens()
    {
        var achados =
            from inicio in Inicios
            from primeiro in Pedidos
            from segundo in Pedidos
            from terceiro in Pedidos
            from erro in Explorar(inicio, transacao: true, primeiro, segundo, terceiro).Violacoes
            select $"[{inicio}] {erro.Key}: {erro.Value}";

        Assert.Empty(achados);
    }

    private static Exploracao Explorar(string inicio, bool transacao, params string[] pedidos) =>
        Agenda.Explorar(agenda =>
        {
            var banco = new Banco(agenda, transacao, inicio);
            return new([.. pedidos.Select((p, i) => ($"{i + 1}", (Func<Task>)(() => Atender(banco, p))))],
                () => banco.Contador == banco.Curtidas.Count ? null : $"contador {banco.Contador}, curtidas {banco.Curtidas.Count}");
        });

    private static Task Atender(Banco banco, string pedido)
    {
        var sessao = new Sessao(banco);
        var visitante = pedido[^1..];
        return pedido.StartsWith("curtir", StringComparison.Ordinal)
            ? Comando(new CurtirPostCommand(PostId, visitante), new CurtirPostCommandHandler(sessao, sessao, new FilaDeEventos()), sessao)
            : Comando(new DescurtirPostCommand(PostId, visitante), new DescurtirPostCommandHandler(sessao, sessao, new FilaDeEventos()), sessao);
    }

    private static Task Comando<T>(T comando, IRequestHandler<T, Unit> handler, IUnitOfWork uow) where T : IRequest<Unit> =>
        new UnitOfWorkBehavior<T, Unit>(uow).Handle(comando, ct => handler.Handle(comando, ct), default);

    private sealed class Banco(Agenda agenda, bool transacao, string inicio)
    {
        public Agenda Agenda => agenda;
        public bool Transacao => transacao;
        public int Contador { get; set; } = inicio.Length;

        /// <summary>Id da linha e visitante. O id importa: descurtir apaga a linha que leu, não a do visitante.</summary>
        public Dictionary<Guid, string> Curtidas { get; } = inicio.ToDictionary(_ => Guid.NewGuid(), v => v.ToString());

        /// <summary>Quem segura a linha do post. Só com transação; em autocommit o UPDATE solta na hora.</summary>
        public Sessao? DonoDaLinha { get; set; }
    }

    /// <summary>Uma requisição: o DbContext dela visto pelas três interfaces que os handlers usam.</summary>
    private sealed class Sessao(Banco banco) : PostRepositorioFake, IPostRepository, ILikeRepository, IUnitOfWork
    {
        private Like? _nova;
        private Like? _apagada;
        private int _delta;

        public async Task<bool> ExisteAsync(Guid postId, string viewerHash, CancellationToken ct = default)
        {
            await banco.Agenda.Passo("vê se já curtiu");
            return banco.Curtidas.ContainsValue(viewerHash);
        }

        public async Task<Like?> ObterAsync(Guid postId, string viewerHash, CancellationToken ct = default)
        {
            await banco.Agenda.Passo("lê a curtida");
            return banco.Curtidas.Where(c => c.Value == viewerHash)
                .Select(c => new Like { Id = c.Key, PostId = postId, ViewerHash = c.Value }).SingleOrDefault();
        }

        public Task AdicionarAsync(Like like, CancellationToken ct = default)
        {
            _nova = like;
            return Task.CompletedTask;
        }

        public void Remover(Like like) => _apagada = like;

        /// <summary>UPDATE ... WHERE qtd + delta >= 0. READ COMMITTED: espera quem segura a linha e relê.</summary>
        public new async Task<int?> AjustarCurtidasAsync(Guid id, int delta, CancellationToken ct = default)
        {
            await banco.Agenda.Passo("ajusta o contador", () => banco.DonoDaLinha is null);
            if (banco.Contador + delta < 0) return null;

            banco.Contador += delta;
            if (banco.Transacao) (banco.DonoDaLinha, _delta) = (this, delta);
            return banco.Contador;
        }

        public async Task<int> CommitAsync(CancellationToken ct = default)
        {
            await banco.Agenda.Passo("commit");
            var erro = Gravar();
            if (banco.DonoDaLinha == this)
            {
                if (erro is not null) banco.Contador -= _delta;
                banco.DonoDaLinha = null;
            }
            return erro is null ? 1 : throw new ConflitoNoBancoException(erro);
        }

        private string? Gravar()
        {
            if (_apagada is not null && !banco.Curtidas.Remove(_apagada.Id)) return "a curtida já sumiu";
            if (_nova is null) return null;
            if (banco.Curtidas.ContainsValue(_nova.ViewerHash)) return "curtida duplicada";
            banco.Curtidas.Add(_nova.Id, _nova.ViewerHash);
            return null;
        }
    }
}
