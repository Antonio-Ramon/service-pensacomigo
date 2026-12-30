using Gridify;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Common;

namespace PensaComigo.Application.Tags.Listar;

public class ListarTagsQuery : GridifyQuery, IQuery<Pagina<TagResponse>>;
