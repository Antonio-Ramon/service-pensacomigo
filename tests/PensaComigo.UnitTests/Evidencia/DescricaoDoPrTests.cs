using PensaComigo.Evidencia;

namespace PensaComigo.UnitTests.Evidencia;

public class DescricaoDoPrTests
{
    private const string Diagrama = "```mermaid\nstateDiagram-v2\n    [*] --> Oculto: moderar\n```";

    private static string Corpo(
        string resumo = "- Muda X", string fluxo = "Não se aplica: só documentação.", string naoVerificado = "- Deploy") =>
        $"## Resumo\n\n{resumo}\n\n## Fluxo\n\n{fluxo}\n\n## Não verificado\n\n{naoVerificado}\n";

    [Fact]
    public void Completa_com_motivo_no_fluxo_passa() => Assert.Empty(DescricaoDoPr.Validar(Corpo()));

    [Fact]
    public void Fluxo_do_post_em_texto_passa_porque_o_diagrama_vem_do_relatorio() =>
        Assert.Empty(DescricaoDoPr.Validar(Corpo(fluxo: "Fluxo do post: publicar vencido não anuncia de novo.")));

    [Fact]
    public void Completa_com_diagrama_passa() => Assert.Empty(DescricaoDoPr.Validar(Corpo(fluxo: Diagrama)));

    [Fact]
    public void Fim_de_linha_do_navegador_passa() =>
        Assert.Empty(DescricaoDoPr.Validar(Corpo(fluxo: Diagrama).Replace("\n", "\r\n")));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Arrumei o bug.")]
    public void Sem_secoes_acusa_as_tres(string? corpo) => Assert.Equal(3, DescricaoDoPr.Validar(corpo).Count);

    [Theory]
    [InlineData("")]
    [InlineData("-")]
    [InlineData("<!-- O que a evidência não prova. -->\n\n-")]
    [InlineData("<!-- comentário sem fechamento\n- Deploy")]
    public void Nao_verificado_sem_conteudo_visivel_reprova(string texto) =>
        Assert.Equal(["a seção \"## Não verificado\" está vazia"], DescricaoDoPr.Validar(Corpo(naoVerificado: texto)));

    [Theory]
    [InlineData("Fluxo do post: ")]
    [InlineData("Mudei o fluxo de moderação.")]
    [InlineData("Não se aplica")]
    [InlineData("Não se aplica: ")]
    [InlineData("Não se aplica: <motivo>")]
    [InlineData("```mermaid\nstateDiagram-v2\n```")]
    [InlineData("```mermaid\nflowchart LR\n    a --> b\n```")]
    public void Fluxo_sem_diagrama_nem_motivo_reprova(string fluxo) =>
        Assert.Contains("Não se aplica", Assert.Single(DescricaoDoPr.Validar(Corpo(fluxo: fluxo))));

    [Fact]
    public void Secao_dentro_de_bloco_de_codigo_nao_conta() =>
        Assert.Equal(3, DescricaoDoPr.Validar("```\n" + Corpo() + "```").Count);

    [Fact]
    public void Template_sem_preencher_reprova()
    {
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(pasta!.FullName, "FEATURE_MAP.md"))) pasta = pasta.Parent;
        var template = File.ReadAllText(Path.Combine(pasta.FullName, ".github", "PULL_REQUEST_TEMPLATE.md"));

        // Três seções presentes e vazias: nenhuma pode "faltar", senão o template está errado.
        var erros = DescricaoDoPr.Validar(template);
        Assert.Equal(3, erros.Count);
        Assert.All(erros, e => Assert.EndsWith("está vazia", e));
    }
}
