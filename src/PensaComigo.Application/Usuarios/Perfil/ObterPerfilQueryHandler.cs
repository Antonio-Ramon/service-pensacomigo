using MediatR;
using PensaComigo.Domain.Exceptions;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Application.Usuarios.Perfil;

public class ObterPerfilQueryHandler(IUsuarioRepository usuarios)
    : IRequestHandler<ObterPerfilQuery, PerfilResponse>
{
    public async Task<PerfilResponse> Handle(ObterPerfilQuery q, CancellationToken ct)
    {
        var u = await usuarios.ObterPorIdAsync(q.UsuarioId, ct)
            ?? throw new NaoEncontradoException("Usuário", q.UsuarioId.ToString());

        return new PerfilResponse(u.Id, u.Nome, u.Email, u.ImagemUrl, u.IsAdmin);
    }
}
