using System.Globalization;
using System.Text.RegularExpressions;
using static PensaComigo.UnitTests.Arquitetura.Codigo;

namespace PensaComigo.UnitTests.Arquitetura;

public partial class RegrasDeCodigoTests
{
    private static readonly string[] Pastas = ["src", "tests", "tools"];

    private static bool ForaDasRegras(string arquivo) => !arquivo.Contains("/Arquitetura/");

    [Theory]
    [InlineData("data-1: não habilite lazy loading", "src", @"UseLazyLoadingProxies")]
    [InlineData("test-R5: não asserte Exception genérica", "tests", @"Throws(Async|Any|AnyAsync)?<(System\.)?Exception>")]
    [InlineData("test-R30: sem asserção trivial", "tests", @"Assert\.True\(true\)")]
    public void Padrao_proibido(string regra, string pasta, string padrao) =>
        Conferir(regra, Contar(pasta, padrao, ForaDasRegras));

    [Fact]
    public void Teste_nao_ganha_estado_estatico_mutavel() =>
        Conferir("test-R3: sem estado estático mutável em teste",
            Contar("tests", @"^\s*((public|private|internal|protected)\s+)*static\s+(?!readonly\b|class\b|async\b|partial\b)[\w<>\[\]?,]+\s+\w+\s*(=(?!>)|;|\{\s*get)", ForaDasRegras),
            "tests/PensaComigo.IntegrationTests/AuthFluxoTests.cs: 1",
            "tests/PensaComigo.IntegrationTests/ImagensTests.cs: 1");

    [Fact]
    public void Teste_nao_engole_excecao() =>
        Conferir("test-R29: não engula exceção em teste", Contar("tests", @"\bcatch\b", ForaDasRegras),
            "tests/PensaComigo.UnitTests/Propriedades/LimiteDeComentariosPropriedadesTests.cs: 1");

    [Fact]
    public void Arquivo_novo_nao_passa_de_200_linhas() =>
        Conferir("Divida o arquivo: o limite é de 200 linhas",
            [.. Pastas.SelectMany(Arquivos)
                .Select(a => (Arquivo: a, Linhas: File.ReadAllLines(Path.Combine(Raiz, a)).Length))
                .Where(f => f.Linhas > 200)
                .Select(f => string.Create(CultureInfo.InvariantCulture, $"{f.Arquivo}: {f.Linhas}"))],
            "src/PensaComigo.Web/Program.cs: 212",
            "tests/PensaComigo.IntegrationTests/ComentariosTests.cs: 385",
            "tests/PensaComigo.IntegrationTests/EditorTests.cs: 226",
            "tests/PensaComigo.IntegrationTests/PostsTests.cs: 420");

    [Fact]
    public void Pacote_tem_uma_versao_so()
    {
        var divergentes = Projetos().SelectMany(p => Referencia().Matches(File.ReadAllText(p)))
            .GroupBy(m => m.Groups[1].Value, m => m.Groups[2].Value)
            .Where(g => g.Distinct().Count() > 1).Select(g => g.Key);

        Assert.Empty(divergentes);
    }

    [Fact]
    public void Projeto_nao_tem_atalho_de_build() =>
        Assert.All(Projetos().Append(Path.Combine(Raiz, "Directory.Build.props")), p => Assert.DoesNotMatch("HintPath|<Target |<Exec |AllowUnsafeBlocks|<NoWarn", File.ReadAllText(p)));

    [Fact]
    public void Todo_projeto_de_teste_esta_na_solucao_e_no_ci()
    {
        var solucao = File.ReadAllText(Path.Combine(Raiz, "service-pensacomigo.slnx"));
        var ci = File.ReadAllText(Path.Combine(Raiz, ".github/workflows/ci.yml"));

        Assert.All(Projetos().Select(Path.GetFileNameWithoutExtension).Where(n => n!.EndsWith("Tests", StringComparison.Ordinal)), n =>
        {
            Assert.Contains($"{n}.csproj", solucao);
            Assert.Contains($"tests/{n}", ci);
        });
    }

    private static List<string> Projetos()
    {
        var projetos = Pastas
            .SelectMany(p => Directory.EnumerateFiles(Path.Combine(Raiz, p), "*.csproj", SearchOption.AllDirectories)).ToList();
        Assert.NotEmpty(projetos);
        return projetos;
    }

    [GeneratedRegex("<PackageReference Include=\"([^\"]+)\" Version=\"([^\"]+)\"")]
    private static partial Regex Referencia();
}
