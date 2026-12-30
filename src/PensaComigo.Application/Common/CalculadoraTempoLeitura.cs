using System.Text.RegularExpressions;
using PensaComigo.Domain.Enums;
using PensaComigo.Domain.ValueObjects;

namespace PensaComigo.Application.Common;

public static partial class CalculadoraTempoLeitura
{
    private const int PalavrasPorMinuto = 200;

    public static int Calcular(IEnumerable<Bloco> blocos)
    {
        var palavras = blocos
            .Where(b => b.Tipo == TipoBloco.Texto && !string.IsNullOrWhiteSpace(b.Html))
            .Sum(b => ContarPalavras(b.Html!));

        return Math.Max(1, (int)Math.Ceiling(palavras / (double)PalavrasPorMinuto));
    }

    private static int ContarPalavras(string html) =>
        Tags().Replace(html, " ")
              .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();
}
