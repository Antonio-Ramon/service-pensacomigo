using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PensaComigo.Application.Auth;
using PensaComigo.Application.Usuarios.Perfil;
using PensaComigo.Persistence;

namespace PensaComigo.IntegrationTests;

public class UsuariosTests(PensaComigoApiFactory factory) : IClassFixture<PensaComigoApiFactory>
{
    [Fact]
    public async Task Me_devolve_o_perfil_do_dono_do_token()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenGenerator>();
        // Dois usuários do seed: um endpoint que devolvesse sempre o primeiro reprovaria.
        var usuarios = await db.Usuarios.Take(2).ToListAsync();
        Assert.Equal(2, usuarios.Count);

        foreach (var usuario in usuarios)
        {
            var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt.Gerar(usuario));

            var perfil = await client.GetFromJsonAsync<PerfilResponse>("/api/v1/usuarios/me");

            Assert.Equal(usuario.Nome, perfil!.Nome);
        }
    }
}
