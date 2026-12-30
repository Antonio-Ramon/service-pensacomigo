using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Usuarios.Perfil;

public record ObterPerfilQuery(Guid UsuarioId) : IQuery<PerfilResponse>;
