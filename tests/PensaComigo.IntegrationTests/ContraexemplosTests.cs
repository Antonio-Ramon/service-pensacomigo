using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using PensaComigo.Application.Auth;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Enums;
using PensaComigo.Persistence;

namespace PensaComigo.IntegrationTests;

/// <summary>
/// Os contraexemplos do modelo (<c>tests/PensaComigo.UnitTests/Formal</c>) repetidos passo a passo na API
/// com Postgres real: provam que o banco do modelo se comporta como o de verdade nesses casos.
/// </summary>
public class ContraexemplosTests(PensaComigoApiFactory factory) : IClassFixture<PensaComigoApiFactory>
{
    [Fact]
    public async Task Descurtidas_simultaneas_do_mesmo_visitante_descontam_uma_vez()
    {
        var post = await CriarPostAsync(StatusPost.Publicado, DateTime.UtcNow);
        var url = $"/api/v1/posts/{post}/curtidas";
        var visitante = $"teste-{Guid.NewGuid():N}/1.0";
        await Visitante(factory.CreateClient(), visitante).PostAsync(url, null);
        await Visitante(factory.CreateClient(), $"outro-{Guid.NewGuid():N}/1.0").PostAsync(url, null);

        HttpStatusCode? noMeio = null;
        using var atrasada = ApiQuePara("FROM likes", async () =>
            noMeio = (await Visitante(factory.CreateClient(), visitante).DeleteAsync(url)).StatusCode);
        var resp = await Visitante(atrasada, visitante).DeleteAsync(url);

        Assert.Equal(HttpStatusCode.NoContent, noMeio);
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        Assert.Equal((1, 1), await ContadorECurtidasAsync(post));
    }

    [Fact]
    public async Task Curtidas_simultaneas_do_mesmo_visitante_somam_uma_vez()
    {
        var post = await CriarPostAsync(StatusPost.Publicado, DateTime.UtcNow);
        var url = $"/api/v1/posts/{post}/curtidas";
        var visitante = $"teste-{Guid.NewGuid():N}/1.0";

        HttpStatusCode? noMeio = null;
        using var atrasada = ApiQuePara("FROM likes", async () =>
            noMeio = (await Visitante(factory.CreateClient(), visitante).PostAsync(url, null)).StatusCode);
        var resp = await Visitante(atrasada, visitante).PostAsync(url, null);

        Assert.Equal(HttpStatusCode.NoContent, noMeio);
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        Assert.Equal((1, 1), await ContadorECurtidasAsync(post));
    }

    [Fact]
    public async Task Publicar_durante_um_reagendamento_recusa_o_segundo()
    {
        var amanha = DateTime.UtcNow.AddDays(1);
        var post = await CriarPostAsync(StatusPost.Agendado, amanha);

        HttpStatusCode? noMeio = null;
        using var atrasada = ApiQuePara("post_tags", async () =>
            noMeio = (await EditarAsync(factory.CreateClient(), post, StatusPost.Publicado, null)).StatusCode);
        var resp = await EditarAsync(atrasada, post, StatusPost.Agendado, amanha.AddDays(1));

        Assert.Equal(HttpStatusCode.OK, noMeio);
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var salvo = await scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>().Posts.AsNoTracking().FirstAsync(p => p.Id == post);
        Assert.Equal(StatusPost.Publicado, salvo.Status);
        Assert.True(salvo.DataPublicacao <= DateTime.UtcNow);
    }

    [Fact]
    public async Task Oito_descurtidas_simultaneas_do_mesmo_visitante_descontam_uma_vez()
    {
        var post = await CriarPostAsync(StatusPost.Publicado, DateTime.UtcNow);
        var url = $"/api/v1/posts/{post}/curtidas";
        var visitante = $"teste-{Guid.NewGuid():N}/1.0";
        foreach (var quem in new[] { visitante, "um/1.0", "dois/1.0", "tres/1.0" })
            (await Visitante(factory.CreateClient(), quem).PostAsync(url, null)).EnsureSuccessStatusCode();

        var clientes = Enumerable.Range(0, 8).Select(_ => Visitante(factory.CreateClient(), visitante)).ToList();
        var respostas = await Task.WhenAll(clientes.Select(c => c.DeleteAsync(url)));

        Assert.All(respostas, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict }));
        Assert.Equal((3, 3), await ContadorECurtidasAsync(post));
    }

    [Fact]
    public async Task Curtida_e_visualizacao_durante_uma_edicao_nao_geram_conflito()
    {
        var post = await CriarPostAsync(StatusPost.Publicado, DateTime.UtcNow);
        string slug;
        using (var scope = factory.Services.CreateScope())
            slug = (await scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>().Posts.AsNoTracking().FirstAsync(p => p.Id == post)).Slug;

        HttpStatusCode[] noMeio = [];
        using var atrasada = ApiQuePara("post_tags", async () => noMeio =
        [
            (await Visitante(factory.CreateClient(), $"teste-{Guid.NewGuid():N}/1.0").PostAsync($"/api/v1/posts/{post}/curtidas", null)).StatusCode,
            (await factory.CreateClient().GetAsync($"/api/v1/posts/{slug}")).StatusCode,
        ]);
        var resp = await EditarAsync(atrasada, post, StatusPost.Publicado, null);

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.OK], noMeio);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        using var depois = factory.Services.CreateScope();
        var salvo = await depois.ServiceProvider.GetRequiredService<PensaComigoDbContext>().Posts.AsNoTracking().FirstAsync(p => p.Id == post);
        Assert.Equal(("Editado", 1, 1), (salvo.Titulo, salvo.QtdCurtidas, salvo.QtdVisualizacoes));
    }

    /// <summary>A mesma API e o mesmo banco, mas parando logo depois da primeira consulta com <paramref name="trecho"/>.</summary>
    private HttpClient ApiQuePara(string trecho, Func<Task> noMeio) =>
        factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.ConfigureDbContext<PensaComigoDbContext>(o => o.AddInterceptors(new Parada(trecho, noMeio))))).CreateClient();

    private sealed class Parada(string trecho, Func<Task> noMeio) : DbCommandInterceptor
    {
        private Func<Task>? _noMeio = noMeio;

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (_noMeio is { } rodar && command.CommandText.Contains(trecho, StringComparison.Ordinal))
            {
                _noMeio = null;
                await rodar();
            }
            return result;
        }
    }

    private static HttpClient Visitante(HttpClient client, string userAgent)
    {
        client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        return client;
    }

    private async Task<HttpResponseMessage> EditarAsync(HttpClient client, Guid post, StatusPost status, DateTime? data)
    {
        using var scope = factory.Services.CreateScope();
        var autor = await scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>().Usuarios.FirstAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", scope.ServiceProvider.GetRequiredService<IJwtTokenGenerator>().Gerar(autor));

        return await client.PutAsJsonAsync($"/api/v1/posts/{post}", new
        {
            titulo = "Editado",
            imagemCapa = "posts/capa.webp",
            tagIds = Array.Empty<Guid>(),
            conteudo = new object[] { new { tipo = TipoBloco.Texto, ordem = 1, html = "<p>respirar fundo</p>" } },
            status,
            dataPublicacao = data,
        });
    }

    private async Task<(int Contador, int Curtidas)> ContadorECurtidasAsync(Guid post)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>();
        return (await db.Posts.AsNoTracking().Where(p => p.Id == post).Select(p => p.QtdCurtidas).FirstAsync(),
            await db.Likes.CountAsync(l => l.PostId == post));
    }

    private async Task<Guid> CriarPostAsync(StatusPost status, DateTime data)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>();
        var post = new Post
        {
            Id = Guid.NewGuid(),
            Titulo = "Contraexemplo",
            Slug = $"contraexemplo-{Guid.NewGuid():N}",
            ImagemCapa = "posts/capa.webp",
            Status = status,
            DataPublicacao = data,
            AutorId = (await db.Usuarios.FirstAsync()).Id,
        };
        db.Posts.Add(post);
        await db.SaveChangesAsync();
        return post.Id;
    }
}
