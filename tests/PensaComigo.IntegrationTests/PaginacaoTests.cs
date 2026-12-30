using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using PensaComigo.Application.Comentarios.Listar;
using PensaComigo.Application.Posts;
using PensaComigo.Domain.Common;
using PensaComigo.Domain.Entities;
using PensaComigo.Domain.Enums;
using PensaComigo.Persistence;

namespace PensaComigo.IntegrationTests;

public class PaginacaoTests(PensaComigoApiFactory factory) : IClassFixture<PensaComigoApiFactory>
{
    private static readonly DateTime Mesma = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("")]
    [InlineData("&orderBy=titulo")]
    [InlineData("&orderBy=dataPublicacao%20desc")]
    public async Task Posts_empatados_saem_em_ordem_de_id(string ordem)
    {
        var (marca, ids) = await CriarPostsAsync(5);
        var client = factory.CreateClient();

        var lidos = new List<Guid>();
        for (var pagina = 1; pagina <= ids.Count; pagina++)
            lidos.AddRange((await client.GetFromJsonAsync<Pagina<PostResumoResponse>>(
                $"/api/v1/posts?filter=titulo=*{marca}&pageSize=1&page={pagina}{ordem}"))!.Items.Select(p => p.Id));

        Assert.Equal(ids.Order(), lidos);
    }

    [Theory]
    [InlineData("")]
    [InlineData("&orderBy=autor")]
    public async Task Comentarios_e_respostas_empatados_saem_em_ordem_de_id(string ordem)
    {
        var (_, posts) = await CriarPostsAsync(1);
        var raizes = Invertidos(4);
        var respostas = Invertidos(4);
        await SalvarAsync([.. raizes.Select(id => Comentario(id, posts[0], null))]);
        await SalvarAsync([.. respostas.Select(id => Comentario(id, posts[0], raizes[0]))]);

        var lidos = await factory.CreateClient().GetFromJsonAsync<Pagina<ComentarioListaResponse>>(
            $"/api/v1/posts/{posts[0]}/comentarios?pageSize=10{ordem}");

        Assert.Equal(raizes.Order(), lidos!.Items.Select(c => c.Id));
        Assert.Equal(respostas.Order(), lidos.Items.Single(c => c.Id == raizes[0]).Respostas.Select(r => r.Id));
    }

    [Fact]
    public async Task Pagina_pede_no_maximo_cem_itens()
    {
        var (marca, posts) = await CriarPostsAsync(101);
        await SalvarAsync([.. Invertidos(101).Select(id => Comentario(id, posts[0], null))]);
        await SalvarAsync([.. Invertidos(101).Select(id => new Tag { Id = id, Nome = $"{marca} {id}", Slug = $"{marca}-{id}" })]);
        var client = factory.CreateClient();

        Assert.Equal(100, (await client.GetFromJsonAsync<Pagina<PostResumoResponse>>(
            $"/api/v1/posts?filter=titulo=*{marca}&pageSize=1000"))!.Items.Count);
        Assert.Equal(100, (await client.GetFromJsonAsync<Pagina<ComentarioListaResponse>>(
            $"/api/v1/posts/{posts[0]}/comentarios?pageSize=1000"))!.Items.Count);
        Assert.Equal(100, (await client.GetFromJsonAsync<Pagina<Application.Tags.TagResponse>>(
            $"/api/v1/tags?filter=slug=*{marca}&pageSize=1000"))!.Items.Count);
    }

    private static List<Guid> Invertidos(int n) => [.. Enumerable.Range(0, n).Select(_ => Guid.NewGuid()).OrderDescending()];

    private static Comentario Comentario(Guid id, Guid post, Guid? pai) => new()
    {
        Id = id,
        PostId = post,
        ParentId = pai,
        Autor = "Leitora",
        Conteudo = "oi",
        Aprovado = true,
        DataCriacao = Mesma,
    };

    private async Task<(string Marca, List<Guid> Ids)> CriarPostsAsync(int n)
    {
        var marca = $"{Guid.NewGuid():N}";
        using var scope = factory.Services.CreateScope();
        var autor = (await scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>().Usuarios.FirstAsync()).Id;
        var ids = Invertidos(n);
        await SalvarAsync([.. ids.Select(id => new Post
        {
            Id = id,
            Titulo = marca,
            Slug = $"pag-{id:N}",
            ImagemCapa = "posts/capa.webp",
            Status = StatusPost.Publicado,
            DataPublicacao = Mesma,
            AutorId = autor,
        })]);
        return (marca, ids);
    }

    private async Task SalvarAsync(object[] linhas)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>();
        foreach (var linha in linhas)
        {
            db.Add(linha);
            await db.SaveChangesAsync();
        }
    }
}
