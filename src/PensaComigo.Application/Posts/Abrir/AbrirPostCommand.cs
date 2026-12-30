using PensaComigo.Application.Messaging;

namespace PensaComigo.Application.Posts.Abrir;

public record AbrirPostCommand(string Slug) : ICommand<PostDetalheResponse>;
