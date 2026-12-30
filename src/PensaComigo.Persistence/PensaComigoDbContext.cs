using Microsoft.EntityFrameworkCore;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Repositories;

namespace PensaComigo.Persistence;

public class PensaComigoDbContext : DbContext, IUnitOfWork
{
    public PensaComigoDbContext(DbContextOptions<PensaComigoDbContext> options)
        : base(options)
    {
    }

    public async Task<int> CommitAsync(CancellationToken ct = default)
    {
        var linhas = await SaveChangesAsync(ct);
        if (Database.CurrentTransaction is not null)
            await Database.CommitTransactionAsync(ct);
        return linhas;
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Comentario> Comentarios => Set<Comentario>();
    public DbSet<Like> Likes => Set<Like>();
    public DbSet<Etapa> Etapas => Set<Etapa>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Busca insensível a acento (issue #30): unaccent() nos maps do Gridify.
        modelBuilder.HasPostgresExtension("unaccent");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PensaComigoDbContext).Assembly);
    }
}
