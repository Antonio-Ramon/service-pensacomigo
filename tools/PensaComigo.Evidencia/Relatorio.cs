using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace PensaComigo.Evidencia;

/// <param name="Conclusao">Resultado do job no GitHub Actions: success, failure, cancelled ou skipped.</param>
/// <param name="Trx">Conteúdo do arquivo TRX; null quando o job não roda testes ou não chegou a gerá-lo.</param>
public sealed record Check(string Nome, string Conclusao, bool RodaTestes = false, string? Trx = null);

public static partial class Relatorio
{
    private const int MaximoListado = 20;

    public static string Gerar(
        MapaDeFuncionalidades mapa, IReadOnlyCollection<string> arquivos, IEnumerable<Check> checks, string commit, string fluxoDoPost, string fluxoNaBase = "")
    {
        var md = new StringBuilder();
        var falhas = new List<string>();

        md.Append("## Relatório de execução\n\n");
        md.Append(CultureInfo.InvariantCulture, $"Gerado pelo CI para o commit `{commit}`, já juntado com a `main`.\n\n");
        md.Append("| Check | Resultado | Aprovados | Reprovados | Ignorados |\n|---|---|---|---|---|\n");
        foreach (var check in checks)
        {
            var contagem = check.RodaTestes ? "sem resultado | sem resultado | sem resultado" : "- | - | -";
            if (check.Trx is not null)
            {
                var trx = XDocument.Parse(check.Trx);
                var ns = trx.Root!.Name.Namespace;
                var c = trx.Descendants(ns + "Counters").Single();
                int N(string nome) => (int)c.Attribute(nome)!;
                contagem = $"{N("passed")} | {N("failed")} | {N("total") - N("executed")}";
                falhas.AddRange(trx.Descendants(ns + "UnitTestResult")
                    .Where(r => (string?)r.Attribute("outcome") == "Failed")
                    .Select(r => (string)r.Attribute("testName")!));
            }

            md.Append(CultureInfo.InvariantCulture, $"| {check.Nome} | {Traduzir(check.Conclusao)} | {contagem} |\n");
        }

        Listar(md, "Testes que reprovaram", falhas);

        md.Append("\n### Funcionalidades tocadas\n\n");
        var afetadas = mapa.Afetadas(arquivos);
        if (afetadas.Count == 0) md.Append("Nenhuma, segundo o `FEATURE_MAP.md`.\n");
        else
        {
            md.Append("| id | Rota | Acesso |\n|---|---|---|\n");
            foreach (var rota in afetadas.SelectMany(f => mapa.Rotas.Where(r => r.Id == f.Id)))
                md.Append(CultureInfo.InvariantCulture, $"| `{rota.Id}` | `{rota.Metodo} {rota.Caminho}` | {rota.Acesso} |\n");
        }

        if (arquivos.Any(TocaOFluxoDoPost))
        {
            md.Append("\n### Fluxo do post\n\n");
            md.Append("O PR toca este fluxo. Diagrama de `docs/fluxo-do-post.md`; só vale com os testes unitários aprovados, que o comparam com a tabela do código.\n\n");
            Comparar(md, Transicoes(fluxoNaBase), Transicoes(fluxoDoPost));
            md.Append(Diagrama().Match(fluxoDoPost.ReplaceLineEndings("\n")) is { Success: true } d ? d.Value : "⚠️ Diagrama não encontrado.").Append('\n');
        }

        // Persistência, Program.cs e afins não pertencem a uma funcionalidade só.
        Listar(md, "Código compartilhado: pode afetar qualquer funcionalidade",
            [.. arquivos.Where(a => a.StartsWith("src/", StringComparison.Ordinal) && !mapa.TemDono(a))]);

        // Sem check obrigatório, ver a mudança é a defesa contra aumentar uma lista congelada.
        Listar(md, "⚠️ Arquivos de regra alterados: confira se nenhuma trava foi afrouxada", [.. arquivos.Where(DefineRegra)]);

        return md.ToString();
    }

    private static void Comparar(StringBuilder md, List<string> antes, List<string> depois)
    {
        List<string> mudancas = [.. antes.Except(depois).Select(t => $"- {t}"), .. depois.Except(antes).Select(t => $"+ {t}")];
        if (antes.Count == 0) md.Append("Sem diagrama na base para comparar.\n\n");
        else if (mudancas.Count == 0) md.Append("Nenhuma transição mudou.\n\n");
        else md.Append("Transições que mudaram:\n\n```diff\n").AppendJoin('\n', mudancas).Append("\n```\n\n");
    }

    private static List<string> Transicoes(string documento) =>
        [.. Diagrama().Match(documento.ReplaceLineEndings("\n")).Value.Split('\n')
            .Select(l => l.Trim()).Where(l => l.Contains("-->", StringComparison.Ordinal))];

    private static bool TocaOFluxoDoPost(string arquivo) => FluxoDoPost.Any(c => arquivo.StartsWith(c, StringComparison.Ordinal));

    /// <summary>Quem declara, executa ou consulta o estado do post. Pasta termina em barra.</summary>
    public static readonly IReadOnlyList<string> FluxoDoPost =
    [
        "docs/fluxo-do-post.md",
        "src/PensaComigo.Application/Posts/",
        "src/PensaComigo.Domain/Entities/Post.cs",
        "src/PensaComigo.Domain/Enums/StatusPost.cs",
        "src/PensaComigo.Domain/Fluxos/",
        "src/PensaComigo.Persistence/Repositories/PostRepository.cs",
    ];

    [GeneratedRegex("```mermaid\n.*?```", RegexOptions.Singleline)]
    private static partial Regex Diagrama();

    private static bool DefineRegra(string arquivo) =>
        arquivo is ".editorconfig" or "docs/regras-hard.md" or "CLAUDE.md"
        || arquivo.StartsWith(".github/", StringComparison.Ordinal)
        || arquivo.Contains("/Arquitetura/", StringComparison.Ordinal)
        || arquivo.StartsWith("tools/PensaComigo.Evidencia/", StringComparison.Ordinal);

    private static void Listar(StringBuilder md, string titulo, List<string> itens)
    {
        if (itens.Count == 0) return;
        md.Append(CultureInfo.InvariantCulture, $"\n### {titulo}\n\n");
        foreach (var item in itens.Take(MaximoListado)) md.Append(CultureInfo.InvariantCulture, $"- `{Limpar(item)}`\n");
        if (itens.Count > MaximoListado) md.Append(CultureInfo.InvariantCulture, $"- e mais {itens.Count - MaximoListado}\n");
    }

    /// <summary>Nome de teste e de arquivo vêm do PR: não podem fechar o trecho de código nem quebrar a linha.</summary>
    private static string Limpar(string texto) =>
        texto.Replace('`', '\'').ReplaceLineEndings(" ");

    private static string Traduzir(string conclusao) => conclusao switch
    {
        "success" => "✅ aprovado",
        "failure" => "❌ reprovado",
        "cancelled" => "⚠️ cancelado",
        "skipped" => "⚠️ não rodou",
        _ => $"⚠️ {conclusao}",
    };
}
