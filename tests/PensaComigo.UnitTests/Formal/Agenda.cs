using System.Runtime.ExceptionServices;

namespace PensaComigo.UnitTests.Formal;

/// <summary>O banco do modelo recusou a gravação (índice único, linha que sumiu, versão velha).</summary>
public sealed class ConflitoNoBancoException(string motivo) : Exception(motivo);

/// <param name="Conferir">Roda quando todos terminam; devolve o que está errado, ou null.</param>
public sealed record Cenario(IReadOnlyList<(string Nome, Func<Task> Corpo)> Atores, Func<string?> Conferir);

/// <param name="Violacoes">Resultado errado e a primeira ordem de passos que leva a ele.</param>
public sealed record Exploracao(int Intercalacoes, IReadOnlyDictionary<string, string> Violacoes);

/// <summary>
/// Verificador exaustivo: executa um cenário em TODAS as ordens possíveis entre os passos dos atores.
/// Cada ator é código assíncrono comum que chama <see cref="Passo"/> antes de tocar o que é compartilhado;
/// só um anda por vez, até o passo seguinte. Sem thread, sem sorteio, sem espera.
/// </summary>
public sealed class Agenda
{
    private readonly List<Ator> _atores = [];
    private readonly List<string> _trilha = [];
    private Ator? _atual;

    private sealed class Ator(string nome)
    {
        public string Nome => nome;
        public Task Fim { get; set; } = Task.CompletedTask;
        public (string Nome, Func<bool> Pode, TaskCompletionSource Seguir)? Espera { get; set; }
    }

    /// <param name="pode">Falso = o ator está bloqueado (linha travada por outro) e não pode ser escolhido.</param>
    public Task Passo(string nome, Func<bool>? pode = null)
    {
        var seguir = new TaskCompletionSource();
        _atual!.Espera = (nome, pode ?? (() => true), seguir);
        return seguir.Task;
    }

    public static Exploracao Explorar(Func<Agenda, Cenario> montar)
    {
        // Com o contexto do xUnit a continuação iria para outra thread; sem ele, roda dentro do SetResult.
        var contexto = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            var escolhas = new List<(int Indice, int De)>();
            var violacoes = new Dictionary<string, string>();
            var total = 0;
            do
            {
                var agenda = new Agenda();
                var erro = agenda.Executar(montar(agenda), escolhas);
                if (erro is not null) violacoes.TryAdd(erro, string.Join(" > ", agenda._trilha));
                total++;
            } while (Avancar(escolhas));

            return new Exploracao(total, violacoes);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(contexto);
        }
    }

    /// <summary>Próxima ordem ainda não vista, em profundidade.</summary>
    private static bool Avancar(List<(int Indice, int De)> escolhas)
    {
        while (escolhas.Count > 0 && escolhas[^1].Indice + 1 == escolhas[^1].De) escolhas.RemoveAt(escolhas.Count - 1);
        if (escolhas.Count == 0) return false;
        escolhas[^1] = (escolhas[^1].Indice + 1, escolhas[^1].De);
        return true;
    }

    private string? Executar(Cenario cenario, List<(int Indice, int De)> escolhas)
    {
        foreach (var (nome, corpo) in cenario.Atores)
        {
            var ator = new Ator(nome);
            _atores.Add(ator);
            Andar(ator, () => ator.Fim = corpo());
        }

        for (var i = 0; _atores.Any(a => a.Espera is not null); i++)
        {
            var prontos = _atores.Where(a => a.Espera is { } e && e.Pode()).ToList();
            if (prontos.Count == 0) return "impasse: todos esperam";
            if (i == escolhas.Count) escolhas.Add((0, prontos.Count));

            var ator = prontos[escolhas[i].Indice];
            var (passo, _, seguir) = ator.Espera!.Value;
            _trilha.Add($"{ator.Nome}: {passo}");
            ator.Espera = null;
            Andar(ator, seguir.SetResult);
        }
        return cenario.Conferir();
    }

    private void Andar(Ator ator, Action seguir)
    {
        _atual = ator;
        seguir();

        if (ator.Fim.Exception?.InnerException is { } erro)
        {
            if (erro is not ConflitoNoBancoException) ExceptionDispatchInfo.Throw(erro);
            _trilha.Add($"{ator.Nome}: {erro.Message}");
        }
        else if (!ator.Fim.IsCompleted && ator.Espera is null)
            throw new InvalidOperationException($"{ator.Nome} esperou por algo que não é um Passo; o modelo não o controla.");
    }
}
