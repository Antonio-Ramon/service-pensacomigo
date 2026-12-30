namespace PensaComigo.Application.Common;

public static class FiltroPalavrao
{
    private static readonly HashSet<string> Proibidas =
    [
        "merda", "porra", "caralho", "foda", "fodase", "buceta", "cu", "cuzao",
        "puta", "putaqueopariu", "viado", "bicha", "corno", "arrombado",
        "desgraca", "filhadaputa", "filhodaputa", "otario", "babaca", "idiota",
        "imbecil", "retardado", "vagabunda", "piranha", "escroto", "bosta",
    ];

    public static bool Contem(string? texto) =>
        !string.IsNullOrWhiteSpace(texto)
        && GeradorSlug.Gerar(texto)
                      .Split('-', StringSplitOptions.RemoveEmptyEntries)
                      .Any(Proibidas.Contains);
}
