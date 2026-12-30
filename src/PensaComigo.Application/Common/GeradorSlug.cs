using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PensaComigo.Application.Common;

public static partial class GeradorSlug
{
    public static string Gerar(string texto)
    {
        var decomposto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var semAcento = new StringBuilder(decomposto.Length);
        foreach (var c in decomposto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                semAcento.Append(c);

        return NaoAlfanumerico().Replace(semAcento.ToString(), "-").Trim('-');
    }

    public static bool TemSlug(string texto) => Gerar(texto).Length > 0;

    public static string ResolverColisao(string slugBase, IEnumerable<string> ocupados)
    {
        var set = ocupados as HashSet<string> ?? [.. ocupados];
        if (!set.Contains(slugBase)) return slugBase;

        for (var n = 2; ; n++)
        {
            var candidato = $"{slugBase}-{n}";
            if (!set.Contains(candidato)) return candidato;
        }
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NaoAlfanumerico();
}
