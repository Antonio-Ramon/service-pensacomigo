using System.Text;
using System.Xml.Linq;

namespace PensaComigo.Evidencia;

/// <param name="Conclusao">Resultado do job no GitHub Actions: success, failure, cancelled ou skipped.</param>
/// <param name="Trx">Conteúdo do arquivo TRX; null quando o job não roda testes ou não chegou a gerá-lo.</param>
public sealed record Check(string Nome, string Conclusao, bool RodaTestes = false, string? Trx = null);

public static class Relatorio
{
    private const int MaximoListado = 20;

    public static string Gerar(
        MapaDeFuncionalidades mapa, IReadOnlyCollection<string> arquivos, IEnumerable<Check> checks, string commit)
    {
        var md = new StringBuilder();
        var falhas = new List<string>();

        md.Append("## Relatório de execução\n\n");
        md.Append($"Gerado pelo CI para o commit `{commit}`, já juntado com a `main`.\n\n");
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

            md.Append($"| {check.Nome} | {Traduzir(check.Conclusao)} | {contagem} |\n");
        }

        Listar(md, "Testes que reprovaram", falhas);

        md.Append("\n### Funcionalidades tocadas\n\n");
        var afetadas = mapa.Afetadas(arquivos);
        if (afetadas.Count == 0) md.Append("Nenhuma, segundo o `FEATURE_MAP.md`.\n");
        else
        {
            md.Append("| id | Rota | Acesso |\n|---|---|---|\n");
            foreach (var rota in afetadas.SelectMany(f => mapa.Rotas.Where(r => r.Id == f.Id)))
                md.Append($"| `{rota.Id}` | `{rota.Metodo} {rota.Caminho}` | {rota.Acesso} |\n");
        }

        // Persistência, Program.cs e afins não pertencem a uma funcionalidade só.
        Listar(md, "Código compartilhado: pode afetar qualquer funcionalidade",
            [.. arquivos.Where(a => a.StartsWith("src/", StringComparison.Ordinal) && !mapa.TemDono(a))]);

        return md.ToString();
    }

    private static void Listar(StringBuilder md, string titulo, List<string> itens)
    {
        if (itens.Count == 0) return;
        md.Append($"\n### {titulo}\n\n");
        foreach (var item in itens.Take(MaximoListado)) md.Append($"- `{Limpar(item)}`\n");
        if (itens.Count > MaximoListado) md.Append($"- e mais {itens.Count - MaximoListado}\n");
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
