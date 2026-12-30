using System.Text.RegularExpressions;

namespace PensaComigo.UnitTests.Arquitetura;

internal static partial class Codigo
{
    public static readonly string Raiz = AcharRaiz();

    public static List<string> Arquivos(string pasta)
    {
        var fontes = Directory.EnumerateFiles(Path.Combine(Raiz, pasta), "*.cs", SearchOption.AllDirectories)
            .Select(c => Path.GetRelativePath(Raiz, c).Replace('\\', '/'))
            .Where(c => !c.Split('/').Any(parte => parte is "bin" or "obj" or "Migrations"))
            .ToList();

        Assert.NotEmpty(fontes);
        return fontes;
    }

    public static IEnumerable<(string Arquivo, string Texto)> Fontes(string pasta) =>
        Arquivos(pasta).Select(c => (c, SemComentarios(File.ReadAllText(Path.Combine(Raiz, c)))));

    public static string SemComentarios(string texto) =>
        Comentario().Replace(texto, "");

    public static List<string> Contar(string pasta, string padrao, Func<string, bool>? vale = null) =>
        [.. Fontes(pasta)
            .Where(f => vale?.Invoke(f.Arquivo) ?? true)
            .Select(f => (f.Arquivo, N: Regex.Matches(f.Texto, padrao, RegexOptions.Multiline).Count))
            .Where(f => f.N > 0)
            .Select(f => $"{f.Arquivo}: {f.N}")
            .Order(StringComparer.Ordinal)];

    public static void Conferir(string regra, List<string> encontrado, params string[] congelado)
    {
        var novas = encontrado.Except(congelado).ToList();
        var mortas = congelado.Except(encontrado).ToList();
        Assert.True(novas.Count == 0 && mortas.Count == 0,
            $"{regra}\nViolação nova (conserte o código):\n  {string.Join("\n  ", novas)}\n" +
            $"Exceção que sobrou (apague ou diminua a linha no teste):\n  {string.Join("\n  ", mortas)}\n" +
            "Regras em docs/regras-hard.md.");
    }

    private static string AcharRaiz()
    {
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);
        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "service-pensacomigo.slnx")))
            pasta = pasta.Parent;
        return pasta?.FullName ?? throw new InvalidOperationException("Raiz do repo não encontrada.");
    }

    [GeneratedRegex(@"/\*.*?\*/|(?<![:""'])//[^\n]*", RegexOptions.Singleline)]
    private static partial Regex Comentario();
}
