using Gridify;
using PensaComigo.Domain.Common;
using PensaComigo.Domain.Entities;

namespace PensaComigo.Domain.Repositories;

public interface IPostRepository
{
    Task<Post?> ObterPorIdAsync(Guid id, CancellationToken ct = default);

    Task<Guid?> ObterAutorIdAsync(Guid id, CancellationToken ct = default);

    Task<bool> ExistePorIdAsync(Guid id, CancellationToken ct = default);

    Task<Pagina<Post>> ListarAsync(IGridifyQuery consulta, Guid? leitorId = null, CancellationToken ct = default);

    Task<Post?> ObterPorSlugAsync(string slug, CancellationToken ct = default);

    Task<Post?> ObterDetalhePorIdAsync(Guid id, CancellationToken ct = default);

    Task IncrementarVisualizacoesAsync(Guid id, CancellationToken ct = default);

    Task<int?> AjustarCurtidasAsync(Guid id, int delta, CancellationToken ct = default);

    Task<IReadOnlyList<string>> ListarSlugsComPrefixoAsync(string prefixo, CancellationToken ct = default);

    Task<Post?> ObterParaEdicaoAsync(Guid id, CancellationToken ct = default);

    Task AdicionarAsync(Post post, CancellationToken ct = default);

    void Remover(Post post);
}
