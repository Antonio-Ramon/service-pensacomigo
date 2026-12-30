using System.Text.RegularExpressions;
using PensaComigo.Domain.Fluxos;
using PensaComigo.UnitTests.Arquitetura;

namespace PensaComigo.UnitTests.Posts;

/// <summary>O diagrama de docs/fluxo-do-post.md sai da tabela. Editar à mão reprova.</summary>
public partial class DiagramaDoPostTests
{
    private const string Comando = "ATUALIZAR_DIAGRAMA=1 dotnet test tests/PensaComigo.UnitTests --filter DiagramaDoPost";

    private static readonly string Documento = Path.Combine(Codigo.Raiz, "docs/fluxo-do-post.md");

    [Fact]
    public void Diagrama_commitado_e_o_gerado_da_tabela()
    {
        var texto = File.ReadAllText(Documento).ReplaceLineEndings("\n");
        if (Environment.GetEnvironmentVariable("ATUALIZAR_DIAGRAMA") == "1")
            File.WriteAllText(Documento, texto = Bloco().Replace(texto, Gerar()));

        Assert.True(Gerar() == Assert.Single(Bloco().Matches(texto)).Value,
            $"docs/fluxo-do-post.md não bate com FluxoDoPost.Transicoes. Gere de novo:\n  {Comando}\nEsperado:\n{Gerar()}");
    }

    /// <summary>O Mermaid aceita nome reservado sem avisar e desenha outro grafo.</summary>
    [Fact]
    public void Nenhum_estado_tem_nome_que_o_mermaid_interpreta() =>
        Assert.All(Enum.GetNames<EstadoPost>(), nome =>
        {
            Assert.Matches("^[A-Za-z]+$", nome);
            Assert.DoesNotContain(nome.ToLowerInvariant(),
                new[] { "state", "end", "note", "direction", "as", "class", "style", "click", "default", "noar" });
        });

    private static string Gerar()
    {
        var estados = Enum.GetValues<EstadoPost>();
        string[] linhas =
        [
            "```mermaid",
            "stateDiagram-v2",
            "    state \"No ar\" as NoAr {",
            .. estados.Where(FluxoDoPost.EstaNoAr).Select(e => $"        {e}"),
            "    }",
            .. FluxoDoPost.Transicoes.Select(t =>
                $"    {t.De?.ToString() ?? "[*]"} --> {t.Para?.ToString() ?? "[*]"}: {t.Evento}" +
                (t.Anuncio == AnuncioPost.Nenhum ? "" : $" / {t.Anuncio}")),
            "```",
        ];
        return string.Join('\n', linhas);
    }

    [GeneratedRegex("```mermaid\n.*?```", RegexOptions.Singleline)]
    private static partial Regex Bloco();
}
