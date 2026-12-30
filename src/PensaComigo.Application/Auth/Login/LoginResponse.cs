namespace PensaComigo.Application.Auth.Login;

public record LoginResponse(string Token, string Nome, string? ImagemUrl);
