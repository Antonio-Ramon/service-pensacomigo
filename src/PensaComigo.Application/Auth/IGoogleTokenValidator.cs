namespace PensaComigo.Application.Auth;

public record GoogleUserInfo(string Email, string GoogleId, string? FotoUrl);

public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo> ValidarAsync(string idToken, CancellationToken ct = default);
}
