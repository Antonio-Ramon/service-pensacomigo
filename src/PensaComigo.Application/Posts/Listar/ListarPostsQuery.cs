using Gridify;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Common;

namespace PensaComigo.Application.Posts.Listar;

public class ListarPostsQuery : GridifyQuery, IQuery<Pagina<PostResumoResponse>>
{
    public Guid? LeitorId { get; set; }
}
