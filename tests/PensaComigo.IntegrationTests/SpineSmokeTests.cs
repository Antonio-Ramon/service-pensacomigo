using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PensaComigo.Persistence;

namespace PensaComigo.IntegrationTests;

public class SpineSmokeTests(PensaComigoApiFactory factory) : IClassFixture<PensaComigoApiFactory>
{
    [Fact]
    public async Task Migration_aplica_e_seed_de_usuarios_esta_presente()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>();

        var nomes = await db.Usuarios.Select(u => u.Nome).ToListAsync();

        Assert.Contains("Antonio Ramon", nomes);
        Assert.Contains("Jessica Rose", nomes);
    }
}
