using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace PensaComigo.Evidencia;

public readonly record struct Chave(string Id, string Arquivo);

public sealed record Mudanca(Chave Chave, int Antes, int Depois)
{
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Chave.Id} {Chave.Arquivo}: {Antes} -> {Depois}");
}

public static class Catraca
{
    public const string Congelado = "analisadores.baseline";
    private const string Excecoes = "analisadores.props";
    private const string Aceite = "# aumento aceito: ";
    private static readonly string[] Pastas = ["src", "tests", "tools"];
    private static readonly string[] Saidas = ["bin", "obj"];

    public static int Rodar(bool regenerar, bool aceitarAumento)
    {
        var atual = Medir(Directory.GetCurrentDirectory());
        var linhas = File.Exists(Congelado) ? File.ReadAllLines(Congelado) : [];
        var congelado = Ler(linhas);
        var subiu = Subiu(congelado, atual);
        var sobrou = Subiu(atual, congelado).ConvertAll(m => new Mudanca(m.Chave, m.Depois, m.Antes));

        if (regenerar) return Regenerar(linhas, atual, subiu, aceitarAumento);

        var propsEmDia = File.Exists(Excecoes) && string.Equals(File.ReadAllText(Excecoes).ReplaceLineEndings("\n"), Props(congelado.Keys), StringComparison.Ordinal);
        Listar("Violação nova (conserte o código)", subiu);
        Listar("Exceção que sobrou (rode a catraca com --regenerar)", sobrou);
        if (!propsEmDia) Console.Error.WriteLine($"{Excecoes} não bate com {Congelado}: rode a catraca com --regenerar.");

        var aprovada = subiu.Count == 0 && sobrou.Count == 0 && propsEmDia;
        Console.WriteLine(aprovada ? string.Create(CultureInfo.InvariantCulture, $"Catraca aprovada: {atual.Values.Sum()} violações congeladas.") : "Catraca reprovada. Regras em docs/regras-hard.md.");
        return aprovada ? 0 : 1;
    }

    public static Dictionary<Chave, int> Ler(IEnumerable<string> linhas)
    {
        var contagens = new Dictionary<Chave, int>();
        foreach (var linha in linhas.Where(l => l.Length > 0 && l[0] != '#'))
        {
            var partes = linha.Split(' ');
            contagens.Add(new(partes[0], partes[1]), int.Parse(partes[2], CultureInfo.InvariantCulture));
        }
        return contagens;
    }

    public static List<Mudanca> Subiu(IReadOnlyDictionary<Chave, int> antes, IReadOnlyDictionary<Chave, int> depois) =>
        [.. depois.Where(d => d.Value > antes.GetValueOrDefault(d.Key))
            .Select(d => new Mudanca(d.Key, antes.GetValueOrDefault(d.Key), d.Value))
            .OrderBy(m => m.Chave.Id, StringComparer.Ordinal)
            .ThenBy(m => m.Chave.Arquivo, StringComparer.Ordinal)];

    public static string Props(IEnumerable<Chave> chaves) =>
        "<Project>\n  <PropertyGroup>\n" +
        $"    <WarningsNotAsErrors>{string.Join(';', chaves.Select(c => c.Id).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))};NU1900;NU1901;NU1902;NU1903;NU1904</WarningsNotAsErrors>\n" +
        "  </PropertyGroup>\n</Project>\n";

    private static int Regenerar(string[] linhas, Dictionary<Chave, int> atual, List<Mudanca> subiu, bool aceitarAumento)
    {
        if (subiu.Count > 0 && !aceitarAumento)
        {
            Listar("Recusado, estas contagens subiriam", subiu);
            Console.Error.WriteLine("Conserte o código. Aumentar é decisão do dono: --aceitar-aumento.");
            return 1;
        }

        IEnumerable<string> aceites = linhas.Length == 0 ? [] : linhas.Where(l => l.StartsWith(Aceite, StringComparison.Ordinal)).Concat(subiu.Select(m => Aceite + m));
        File.WriteAllText(Congelado, string.Concat(aceites.Concat(atual.Select(c => string.Create(CultureInfo.InvariantCulture, $"{c.Key.Id} {c.Key.Arquivo} {c.Value}")).Order(StringComparer.Ordinal)).Select(l => l + "\n")));
        File.WriteAllText(Excecoes, Props(atual.Keys));
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{Congelado} regenerado: {atual.Values.Sum()} violações."));
        return 0;
    }

    private static void Listar(string titulo, List<Mudanca> mudancas)
    {
        if (mudancas.Count == 0) return;
        Console.Error.WriteLine($"{titulo}:");
        foreach (var mudanca in mudancas) Console.Error.WriteLine($"  {mudanca}");
    }

    private static Dictionary<Chave, int> Medir(string raiz)
    {
        var projetos = Pastas
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(raiz, p), "*.csproj", SearchOption.AllDirectories))
            .Order(StringComparer.Ordinal)
            .ToList();

        foreach (var pasta in projetos.Select(p => Path.GetDirectoryName(p)!)) Limpar(pasta);
        foreach (var projeto in projetos) Compilar(projeto);

        var achados = new HashSet<(Chave Chave, int Linha, int Coluna)>();
        foreach (var projeto in projetos) Colher(raiz, projeto, achados);

        return new(achados.GroupBy(a => a.Chave).ToDictionary(g => g.Key, g => g.Count()));
    }

    private static void Limpar(string pasta)
    {
        var sarif = Path.Combine(pasta, "obj", "catraca.sarif");
        if (File.Exists(sarif)) File.Delete(sarif);
        foreach (var saida in Saidas.Select(s => Path.Combine(pasta, s, "Catraca")).Where(Directory.Exists))
            Directory.Delete(saida, recursive: true);
    }

    private static void Compilar(string projeto)
    {
        using var build = Process.Start("dotnet", ["build", projeto, "-c", "Catraca", "-p:TreatWarningsAsErrors=false", "-clp:ErrorsOnly", "--nologo"]);
        build.WaitForExit();
        if (build.ExitCode != 0) throw new InvalidOperationException($"Não compilou: {projeto}");
    }

    private static void Colher(string raiz, string projeto, HashSet<(Chave Chave, int Linha, int Coluna)> achados)
    {
        using var sarif = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(projeto)!, "obj", "catraca.sarif")));
        foreach (var achado in sarif.RootElement.GetProperty("runs").EnumerateArray().SelectMany(r => r.GetProperty("results").EnumerateArray()))
        {
            if (achado.TryGetProperty("suppressions", out _)) continue;
            var (arquivo, linha, coluna) = Local(achado, projeto);
            var relativo = Path.GetRelativePath(raiz, arquivo).Replace('\\', '/');
            if (relativo.Split('/').Any(parte => parte is "obj" or "Migrations")) continue;
            achados.Add((new(achado.GetProperty("ruleId").GetString()!, relativo), linha, coluna));
        }
    }

    private static (string Arquivo, int Linha, int Coluna) Local(JsonElement achado, string projeto)
    {
        if (!achado.TryGetProperty("locations", out var locais) || locais.GetArrayLength() == 0) return (projeto, 0, 0);
        var fisico = locais[0].GetProperty("physicalLocation");
        var regiao = fisico.GetProperty("region");
        return (new Uri(fisico.GetProperty("artifactLocation").GetProperty("uri").GetString()!).LocalPath,
            regiao.GetProperty("startLine").GetInt32(), regiao.GetProperty("startColumn").GetInt32());
    }
}
