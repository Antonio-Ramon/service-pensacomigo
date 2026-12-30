using PensaComigo.Domain.Entities;

namespace PensaComigo.Application.Auth;

public interface IJwtTokenGenerator
{
    string Gerar(Usuario usuario);
}
