namespace PensaComigo.Application.Auth;

public interface IGoogleCodeExchanger
{
    Task<string> TrocarCodePorIdTokenAsync(string code, string redirectUri, CancellationToken ct = default);
}
