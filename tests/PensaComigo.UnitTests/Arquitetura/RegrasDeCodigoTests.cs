using System.Text.RegularExpressions;
using static PensaComigo.UnitTests.Arquitetura.Codigo;

namespace PensaComigo.UnitTests.Arquitetura;

/// <summary>
/// Regras de docs/regras-hard.md que nenhum analisador cobre. Busca por texto: pega descuido,
/// não é prova. O id de cada regra é o do documento.
/// </summary>
public partial class RegrasDeCodigoTests
{
    private static readonly string[] Pastas = ["src", "tests", "tools"];

    private static bool ForaDasRegras(string arquivo) => !arquivo.Contains("/Arquitetura/");

    [Theory]
    [InlineData("data-1: não habilite lazy loading", "src", @"UseLazyLoadingProxies")]
    [InlineData("data-2: use migrations, não EnsureCreated", "src", @"EnsureCreated")]
    [InlineData("data-2: use migrations, não EnsureCreated", "tests", @"EnsureCreated")]
    [InlineData("data-3: SQL cru só interpolado", "src", @"\b(FromSqlRaw|ExecuteSqlRaw(Async)?|SqlQueryRaw)\b")]
    [InlineData("data-4: não sobreponha operações no mesmo DbContext", "src/PensaComigo.Persistence", @"Task\.WhenAll")]
    [InlineData("diag-A1: não bloqueie código assíncrono", "src", @"\.Result\b|\.Wait\(\)|GetAwaiter\(\)\s*\.GetResult\(\)")]
    [InlineData("diag-A2: não use async void", "src", @"\basync\s+void\b")]
    [InlineData("diag-A2: não use async void", "tests", @"\basync\s+void\b")]
    [InlineData("diag-A3: não crie HttpClient por chamada", "src", @"new\s+HttpClient\s*[({]")]
    [InlineData("diag-B21: sem unsafe", "src", @"\bunsafe\b")]
    [InlineData("test-R1: não sincronize teste com Thread.Sleep", "tests", @"Thread\.Sleep")]
    [InlineData("test-R2: não pule teste", "tests", @"\bSkip\s*=")]
    [InlineData("test-R4: espere a asserção assíncrona", "tests", @"^\s*Assert\.\w*(Throws|Raises)\w*Async")]
    [InlineData("test-R5: não asserte Exception genérica", "tests", @"Throws(Async|Any|AnyAsync)?<(System\.)?Exception>")]
    [InlineData("test-R6: sem Console.Write em teste", "tests", @"Console\.Write")]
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
            "tests/PensaComigo.UnitTests/Propriedades/LimiteDeComentariosPropriedadesTests.cs: 1"); // conta as recusas

    [Fact]
    public void Codigo_novo_nao_le_o_relogio_do_ambiente() =>
        Conferir("test-R22: receba TimeProvider ou a data por parâmetro", Contar("src", @"DateTime(Offset)?\.(Utc)?Now"),
            "src/PensaComigo.Application/Comentarios/LimitadorDeComentarios.cs: 1",
            "src/PensaComigo.Application/Posts/Abrir/AbrirPostCommandHandler.cs: 1",
            "src/PensaComigo.Application/Posts/Criar/CriarPostCommandHandler.cs: 1",
            "src/PensaComigo.Application/Posts/Editar/EditarPostCommandHandler.cs: 3",
            "src/PensaComigo.Application/Posts/PostEscritaValidator.cs: 1",
            "src/PensaComigo.Persistence/Repositories/PostRepository.cs: 1",
            "src/PensaComigo.Web/Auth/JwtTokenGenerator.cs: 1");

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
        Assert.All(Projetos(), p => Assert.DoesNotMatch("HintPath|<Target |<Exec |AllowUnsafeBlocks|<NoWarn", File.ReadAllText(p)));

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
