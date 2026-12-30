namespace PensaComigo.Application.Usuarios.Perfil;

public record PerfilResponse(Guid Id, string Nome, string Email, string ImagemUrl, bool IsAdmin);
