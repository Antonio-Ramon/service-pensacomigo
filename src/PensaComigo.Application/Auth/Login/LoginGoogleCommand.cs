using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Auth.Login;

/// <summary>É um Command (não Query) porque o primeiro login grava google_id/foto → commita.</summary>
public record LoginGoogleCommand(string IdToken) : ICommand<LoginResponse>;
