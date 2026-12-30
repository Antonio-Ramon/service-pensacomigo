using System.Text.RegularExpressions;

namespace PensaComigo.Evidencia;

/// <summary>Confere a parte do PR que só quem escreve sabe dizer. O resto vem do relatório do CI.</summary>
public static partial class DescricaoDoPr
{
    public static IReadOnlyList<string> Validar(string? corpo)
    {
        // Comentário sem fechamento esconde o resto da página no GitHub, então vai até o fim.
        var visivel = Comentario().Replace((corpo ?? "").ReplaceLineEndings("\n"), "");
        var secoes = Secoes(visivel);
        var erros = new List<string>();

        foreach (var titulo in new[] { "Resumo", "Fluxo", "Não verificado" })
        {
            if (!secoes.TryGetValue(titulo, out var texto)) erros.Add($"falta a seção \"## {titulo}\"");
            else if (!texto.Any(char.IsLetterOrDigit)) erros.Add($"a seção \"## {titulo}\" está vazia");
            else if (titulo == "Fluxo" && !Diagrama().IsMatch(texto) && !NaoSeAplica().IsMatch(texto) && !SoOFluxoDoPost().IsMatch(texto))
                erros.Add("\"## Fluxo\" precisa de \"Fluxo do post: <o que mudou>\", de \"Não se aplica: <motivo>\" ou, para outro fluxo, de um diagrama mermaid stateDiagram-v2");
        }

        return erros;
    }

    private static Dictionary<string, string> Secoes(string texto)
    {
        var secoes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? atual = null;
        var emBloco = false;
        foreach (var linha in texto.Split('\n'))
        {
            if (linha.TrimStart().StartsWith("```")) emBloco = !emBloco;
            if (!emBloco && linha.StartsWith("## ")) secoes.TryAdd(atual = linha[3..].Trim(), "");
            else if (atual is not null) secoes[atual] += linha + "\n";
        }

        return secoes;
    }

    [GeneratedRegex("<!--.*?(-->|$)", RegexOptions.Singleline)]
    private static partial Regex Comentario();

    [GeneratedRegex(@"```mermaid\s+stateDiagram-v2\s+[^`]*-->[^`]*```")]
    private static partial Regex Diagrama();

    [GeneratedRegex(@"^Não se aplica:[ \t]*\w.{4,}", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex NaoSeAplica();

    [GeneratedRegex(@"^Fluxo do post:[ \t]*\w.{4,}", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex SoOFluxoDoPost();
}
