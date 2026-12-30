using PensaComigo.Application.Messaging;
using PensaComigo.Application.Posts;
using PensaComigo.Domain.Common;

namespace PensaComigo.Application.Autores;

public record ListarAutoresQuery : IQuery<Pagina<AutorResponse>>;
