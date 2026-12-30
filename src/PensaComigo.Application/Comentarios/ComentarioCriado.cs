using MediatR;

namespace PensaComigo.Application.Comentarios;

public record ComentarioCriado(ComentarioResponse Comentario) : INotification;
