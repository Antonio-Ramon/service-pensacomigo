namespace PensaComigo.Application.Links;

public interface IBuscadorPaginaExterna
{
    Task<string> BaixarHtmlAsync(string url, CancellationToken ct = default);
}
