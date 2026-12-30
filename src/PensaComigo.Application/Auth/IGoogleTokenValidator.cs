namespace PensaComigo.Application.Auth;

public record GoogleUserInfo(string Email, string GoogleId, string? FotoUrl);

/// <summary>
/// Seam: nos testes de integração esta interface é trocada por um fake — não dá pra
/// bater no Google de verdade.
/// </summary>
public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo> ValidarAsync(string idToken, CancellationToken ct = default);
}
