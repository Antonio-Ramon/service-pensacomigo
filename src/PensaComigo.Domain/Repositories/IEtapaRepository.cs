using PensaComigo.Domain.Entities;

namespace PensaComigo.Domain.Repositories;

public interface IEtapaRepository
{
    Task<IReadOnlyList<Etapa>> ListarAsync(CancellationToken ct = default);

    Task<bool> ExistePorIdAsync(Guid id, CancellationToken ct = default);
}
