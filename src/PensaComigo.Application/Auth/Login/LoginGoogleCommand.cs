using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Auth.Login;

public record LoginGoogleCommand(string IdToken) : ICommand<LoginResponse>;
