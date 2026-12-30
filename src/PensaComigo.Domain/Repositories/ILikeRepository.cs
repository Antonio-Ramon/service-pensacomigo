using PensaComigo.Domain.Entities;

namespace PensaComigo.Domain.Repositories;

public interface ILikeRepository
{
    Task<bool> ExisteAsync(Guid postId, string viewerHash, CancellationToken ct = default);

    Task<Like?> ObterAsync(Guid postId, string viewerHash, CancellationToken ct = default);

    Task AdicionarAsync(Like like, CancellationToken ct = default);

    void Remover(Like like);
}
