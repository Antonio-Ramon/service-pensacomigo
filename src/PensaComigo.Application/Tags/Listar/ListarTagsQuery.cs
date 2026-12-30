using Gridify;
using PensaComigo.Application.Messaging;
using PensaComigo.Domain.Common;

namespace PensaComigo.Application.Tags.Listar;

/// <summary>Classe (não record) porque record não herda de classe comum.</summary>
public class ListarTagsQuery : GridifyQuery, IQuery<Pagina<TagResponse>>;
