using Gridify;
using PensaComigo.Domain.Common;
using PensaComigo.Domain.Entities;

namespace PensaComigo.Domain.Repositories;

public interface IComentarioRepository
{
    Task<Comentario?> ObterPorIdAsync(Guid id, CancellationToken ct = default);

    Task<Pagina<Comentario>> ListarAsync(
        Guid postId, IGridifyQuery consulta, bool incluirOcultos = false, CancellationToken ct = default);

    Task AdicionarAsync(Comentario comentario, CancellationToken ct = default);

    void Remover(Comentario comentario);
}
