namespace PensaComigo.Application.Links;

public record LinkPreviewResponse(
    string Url,
    string? Titulo,
    string? Descricao,
    string? Thumbnail,
    string? SiteName);
