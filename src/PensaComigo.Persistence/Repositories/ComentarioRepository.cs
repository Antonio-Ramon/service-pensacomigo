using Gridify;
using Gridify.EntityFramework;
using Microsoft.EntityFrameworkCore;
using PensaComigo.Domain.Common;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Persistence.Repositories;

public class ComentarioRepository(PensaComigoDbContext db) : IComentarioRepository
{
    public Task<Comentario?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        db.Comentarios.FirstOrDefaultAsync(c => c.Id == id, ct);

    private static readonly IGridifyMapper<Comentario> Mapper = new GridifyMapper<Comentario>()
        .AddMap("id", c => c.Id)
        .AddMap("autor", c => c.Autor)
        .AddMap("dataCriacao", c => c.DataCriacao);

    public async Task<Pagina<Comentario>> ListarAsync(
        Guid postId, IGridifyQuery consulta, bool incluirOcultos = false, CancellationToken ct = default)
    {
        consulta.Limitar("dataCriacao");

        var raizes = db.Comentarios.AsNoTracking()
            .Where(c => c.PostId == postId && (incluirOcultos || c.Aprovado) && c.ParentId == null)
            .Include(c => c.Usuario)
            .Include(c => c.Respostas.Where(r => incluirOcultos || r.Aprovado).OrderBy(r => r.DataCriacao).ThenBy(r => r.Id))
                .ThenInclude(r => r.Usuario);

        var (total, query) = await raizes.GridifyQueryableAsync(consulta, Mapper, ct);

        return new Pagina<Comentario>(await query.ToListAsync(ct), total);
    }

    public async Task AdicionarAsync(Comentario comentario, CancellationToken ct = default) =>
        await db.Comentarios.AddAsync(comentario, ct);

    public void Remover(Comentario comentario) => db.Comentarios.Remove(comentario);
}
