using Gridify;
using PensaComigo.Domain.Common;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.UnitTests.Fakes;

/// <summary>Para escrever post sem tag. O resto estoura, como no <see cref="PostRepositorioFake"/>.</summary>
public sealed class SemTagsFake : ITagRepository
{
    public Task<List<Tag>> ObterPorIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default) => Task.FromResult(new List<Tag>());

    public Task<Tag?> ObterPorIdAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<Pagina<Tag>> ListarAsync(IGridifyQuery consulta, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<bool> ExistePorSlugAsync(string slug, CancellationToken ct = default) => throw new NotSupportedException();
    public Task AdicionarAsync(Tag tag, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<int> ContarPostsAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
    public void Remover(Tag tag) => throw new NotSupportedException();
}
