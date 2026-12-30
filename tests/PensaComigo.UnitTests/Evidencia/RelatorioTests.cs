using PensaComigo.Evidencia;

namespace PensaComigo.UnitTests.Evidencia;

public class RelatorioTests
{
    private static readonly MapaDeFuncionalidades Mapa = new("""
        ## Funcionalidades

        | id | O que faz | Código | Testes |
        |---|---|---|---|
        | `tags` | Tags | `src/App/Tags`, `src/Web/TagsController.cs` | `TagsTests` |
        | `posts` | Posts | `src/App/Posts` | `PostsTests` |

        ## Rotas

        | id | Método | Rota | Acesso |
        |---|---|---|---|
        | `tags` | GET | `/api/v1/tags` | público |
        | `posts` | POST | `/api/v1/posts` | logado |
        """);

    private const string Trx = """
        <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <Results>
            <UnitTestResult testName="Passa" outcome="Passed" />
            <UnitTestResult testName="Quebra(&quot;`x`&#10;y&quot;)" outcome="Failed" />
          </Results>
          <ResultSummary><Counters total="5" executed="4" passed="3" failed="1" /></ResultSummary>
        </TestRun>
        """;

    [Theory]
    [InlineData(".editorconfig", true)]
    [InlineData("tests/PensaComigo.UnitTests/Arquitetura/ArquiteturaTests.cs", true)]
    [InlineData("src/PensaComigo.Domain/Entities/Post.cs", false)]
    public void Avisa_quando_um_arquivo_de_regra_muda(string arquivo, bool avisa) =>
        Assert.Equal(avisa, Gerar([arquivo]).Contains("Arquivos de regra alterados", StringComparison.Ordinal));

    [Fact]
    public void Mostra_so_as_transicoes_que_mudaram()
    {
        var md = Relatorio.Gerar(
            Mapa, ["docs/fluxo-do-post.md"], [], "abc123",
            "```mermaid\nstateDiagram-v2\n    [*] --> A\n    A --> C: Ir\n```",
            "```mermaid\nstateDiagram-v2\n    [*] --> A\n    A --> B: Ir\n```");

        Assert.Contains("```diff\n- A --> B: Ir\n+ A --> C: Ir\n```", md, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("```mermaid\n    [*] --> A\n```", "Nenhuma transição mudou")]
    [InlineData("", "Sem diagrama na base para comparar")]
    public void Diz_quando_nao_ha_o_que_comparar(string antes, string aviso) =>
        Assert.Contains(aviso, Relatorio.Gerar(
            Mapa, ["docs/fluxo-do-post.md"], [], "abc123", "```mermaid\n    [*] --> A\n```", antes), StringComparison.Ordinal);

    [Fact]
    public void Avisa_quando_a_catraca_afrouxa() =>
        Assert.Contains("- `CA1 a.cs: 1 -> 2`", Relatorio.Gerar(
            Mapa, [], [], "abc123", "", afrouxada: [new Mudanca(new Chave("CA1", "a.cs"), 1, 2)]), StringComparison.Ordinal);

    private static string Gerar(string[] arquivos, params Check[] checks) =>
        Relatorio.Gerar(Mapa, arquivos, checks, "abc123", "# Fluxo\n```mermaid\nstateDiagram-v2\n    [*] --> A\n```\nfim");

    [Theory]
    [InlineData("src/PensaComigo.Domain/Fluxos/FluxoDoPost.cs", true)]
    [InlineData("src/PensaComigo.Application/Posts/Editar/EditarPostCommandHandler.cs", true)]
    [InlineData("src/PensaComigo.Application/Tags/TagResponse.cs", false)]
    public void Mostra_o_diagrama_so_quando_o_pr_toca_o_fluxo_do_post(string arquivo, bool mostra) =>
        Assert.Equal(mostra, Gerar([arquivo]).Contains("```mermaid\nstateDiagram-v2\n    [*] --> A\n```\n", StringComparison.Ordinal));

    [Fact]
    public void Todo_caminho_do_fluxo_do_post_existe() =>
        Assert.All(Relatorio.FluxoDoPost, c => Assert.True(Path.Exists(Path.Combine(Arquitetura.Codigo.Raiz, c)), c));

    [Fact]
    public void Mostra_contagem_e_nome_do_teste_que_reprovou()
    {
        var md = Gerar([], new Check("Testes unitários", "failure", true, Trx));

        Assert.Contains("| Testes unitários | ❌ reprovado | 3 | 1 | 1 |", md);
        Assert.Contains("- `Quebra(\"'x' y\")`\n", md);
        Assert.DoesNotContain("`Passa`", md);
        Assert.Contains("`abc123`", md);
    }

    [Fact]
    public void Job_de_teste_sem_trx_nao_parece_aprovado()
    {
        var md = Gerar([], new Check("Testes de integração", "failure", true));

        Assert.Contains("| ❌ reprovado | sem resultado | sem resultado | sem resultado |", md);
    }

    [Theory]
    [InlineData("src/App/Tags/Criar/CriarTagCommand.cs")]
    [InlineData("src/Web/TagsController.cs")]
    [InlineData("tests/IntegrationTests/TagsTests.cs")]
    public void Lista_so_as_rotas_da_funcionalidade_tocada(string arquivo)
    {
        var md = Gerar([arquivo]);

        Assert.Contains("| `tags` | `GET /api/v1/tags` | público |", md);
        Assert.DoesNotContain("`posts`", md);
        Assert.DoesNotContain("Código compartilhado", md);
    }

    [Theory]
    [InlineData("src/Web/Program.cs")]
    [InlineData("src/App/TagsAntigas/X.cs")]
    public void Codigo_sem_dono_e_avisado_como_compartilhado(string arquivo)
    {
        var md = Gerar([arquivo]);

        Assert.Contains("Código compartilhado", md);
        Assert.Contains($"- `{arquivo}`", md);
        Assert.DoesNotContain("`tags`", md);
    }

    [Fact]
    public void Documentacao_nao_toca_funcionalidade()
    {
        var md = Gerar(["README.md"]);

        Assert.Contains("Nenhuma, segundo o `FEATURE_MAP.md`.", md);
        Assert.DoesNotContain("Código compartilhado", md);
    }
}
