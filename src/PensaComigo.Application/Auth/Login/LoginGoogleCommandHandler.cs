using MediatR;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Application.Auth.Login;

/// <summary>Só entra quem já está no seed: fora dele, recusa.</summary>
public class LoginGoogleCommandHandler(
    IGoogleTokenValidator google,
    IUsuarioRepository usuarios,
    IJwtTokenGenerator jwt) : IRequestHandler<LoginGoogleCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(LoginGoogleCommand cmd, CancellationToken ct)
    {
        var conta = await google.ValidarAsync(cmd.IdToken, ct);

        var usuario = await usuarios.ObterPorEmailAsync(conta.Email, ct)
            ?? throw new NaoEncontradoException("Usuário", conta.Email);

        if (usuario.GoogleId is null)
        {
            usuario.GoogleId = conta.GoogleId;
            if (conta.FotoUrl is not null)
                usuario.ImagemUrl = conta.FotoUrl;
        }

        return new LoginResponse(jwt.Gerar(usuario), usuario.Nome, usuario.ImagemUrl);
    }
}
