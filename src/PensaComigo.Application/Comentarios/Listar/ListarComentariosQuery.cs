using Gridify;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Common;

namespace PensaComigo.Application.Comentarios.Listar;

public class ListarComentariosQuery(Guid postId, IGridifyQuery consulta)
    : IQuery<Pagina<ComentarioListaResponse>>
{
    public Guid PostId { get; } = postId;

    public IGridifyQuery Consulta { get; } = consulta;

    public bool IncluirOcultos { get; init; }
}
