using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PensaComigo.Persistence;
using Testcontainers.PostgreSql;

namespace PensaComigo.IntegrationTests;

public sealed class PensaComigoApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:Key", "chave-de-teste-com-mais-de-32-bytes-para-hs256!!");
        builder.UseSetting("Visitantes:Pepper", "pepper-de-teste-com-32-caracteres!");
        builder.UseSetting("ProxiesConfiaveis:0", "127.0.0.1");
        builder.UseSetting("ProxiesConfiaveis:1", "10.0.0.0/8");
        builder.UseSetting("Supabase:Url", "https://teste.supabase.co");
        builder.UseSetting("Supabase:ServiceRoleKey", "chave-de-teste");
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await _postgres.StartAsync();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>();
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }
}
