using System.Text.RegularExpressions;

namespace PensaComigo.Evidencia;

public sealed record Funcionalidade(string Id, string[] Codigo, string[] Testes);

public sealed record Rota(string Id, string Metodo, string Caminho, string Acesso);

/// <summary>Lê as tabelas do FEATURE_MAP.md.</summary>
public sealed partial class MapaDeFuncionalidades
{
    public IReadOnlyList<Funcionalidade> Funcionalidades { get; }
    public IReadOnlyList<Rota> Rotas { get; }

    public MapaDeFuncionalidades(string markdown)
    {
        var linhas = markdown.ReplaceLineEndings("\n").Split('\n');
        Funcionalidades = [.. Tabela(linhas, "Funcionalidades")
            .Select(c => new Funcionalidade(Codigos(c[0]).Single(), Codigos(c[2]), Codigos(c[3])))];
        Rotas = [.. Tabela(linhas, "Rotas")
            .Select(c => new Rota(Codigos(c[0]).Single(), c[1], Codigos(c[2]).Single(), c[3]))];
    }

    /// <summary>Funcionalidades cujo código ou teste está entre os arquivos alterados.</summary>
    public IReadOnlyList<Funcionalidade> Afetadas(IReadOnlyCollection<string> arquivos) =>
        [.. Funcionalidades.Where(f => arquivos.Any(a => Pertence(f, a)))];

    public bool TemDono(string arquivo) => Funcionalidades.Any(f => Pertence(f, arquivo));

    private static bool Pertence(Funcionalidade f, string arquivo) =>
        f.Codigo.Any(c => arquivo == c || arquivo.StartsWith(c + "/", StringComparison.Ordinal))
        || f.Testes.Contains(Path.GetFileNameWithoutExtension(arquivo));

    private static IEnumerable<string[]> Tabela(string[] linhas, string titulo) =>
        linhas.SkipWhile(l => l != $"## {titulo}").Skip(1)
            .TakeWhile(l => !l.StartsWith("## "))
            .Where(l => l.StartsWith("| `"))
            .Select(l => l.Trim('|').Split('|').Select(c => c.Trim()).ToArray());

    private static string[] Codigos(string celula) =>
        [.. Codigo().Matches(celula).Select(m => m.Groups[1].Value)];

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex Codigo();
}
