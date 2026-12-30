using System.Runtime.ExceptionServices;

namespace PensaComigo.UnitTests.Formal;

public sealed class ConflitoNoBancoException(string motivo) : Exception(motivo);

public sealed record Cenario(IReadOnlyList<(string Nome, Func<Task> Corpo)> Atores, Func<string?> Conferir);

public sealed record Exploracao(int Intercalacoes, IReadOnlyDictionary<string, string> Violacoes);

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

    public Task Passo(string nome, Func<bool>? pode = null)
    {
        var seguir = new TaskCompletionSource();
        _atual!.Espera = (nome, pode ?? (() => true), seguir);
        return seguir.Task;
    }

    public static Exploracao Explorar(Func<Agenda, Cenario> montar)
    {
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
