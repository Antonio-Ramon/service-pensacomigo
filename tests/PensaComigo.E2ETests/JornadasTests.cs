using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR.Client;
using PensaComigo.Application.Comentarios;
using PensaComigo.Application.Comentarios.Listar;
using PensaComigo.Application.Links;
using PensaComigo.Application.Posts;
using PensaComigo.Domain.Common;
using PensaComigo.Domain.Enums;
using Xunit.Abstractions;

namespace PensaComigo.E2ETests;

/// <summary>
/// Jornadas inteiras por HTTP e WebSocket, sem olhar o banco: o que um passo grava, outro cliente lê.
/// Regra de uma requisição só fica nos testes de integração.
/// </summary>
public class JornadasTests(ApiReal api, ITestOutputHelper saida) : IClassFixture<ApiReal>, IAsyncLifetime
{
    private static readonly TimeSpan Prazo = TimeSpan.FromSeconds(10);

    public Task InitializeAsync() => Task.CompletedTask;

    // Vale para todo teste: a API não pode ter procurado destino externo sem cadastro.
    public Task DisposeAsync()
    {
        saida.WriteLine(api.Log);
        Assert.Empty(api.Internet.RetirarSemCadastro());
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Autor_cria_rascunho_publica_e_edita_e_o_visitante_acompanha()
    {
        using var autor = api.Cliente(api.AutorA);
        using var visitante = api.Cliente();
        await using var hub = api.Hub();
        var post = await CriarAsync(autor, "Primeiro título", StatusPost.Rascunho);
        var publicado = Esperar<string>(hub, "PostPublicado");
        await hub.StartAsync();

        using var antes = await visitante.GetAsync($"/api/v1/posts/{post.Slug}");
        Assert.Equal(HttpStatusCode.NotFound, antes.StatusCode);

        (await autor.PutAsJsonAsync($"/api/v1/posts/{post.Id}", Corpo("Primeiro título", StatusPost.Publicado)))
            .EnsureSuccessStatusCode();
        Assert.Equal(post.Slug, await publicado.WaitAsync(Prazo));

        (await autor.PutAsJsonAsync($"/api/v1/posts/{post.Id}", Corpo("Título revisado", StatusPost.Publicado)))
            .EnsureSuccessStatusCode();
        var lido = await visitante.GetFromJsonAsync<PostDetalheResponse>($"/api/v1/posts/{post.Slug}");
        Assert.Equal("Título revisado", lido!.Titulo);
        Assert.Equal(api.AutorA.Id, lido.Autor.Id);
    }

    [Fact]
    public async Task Autor_nao_abre_nao_edita_e_nao_apaga_post_de_outro()
    {
        using var dono = api.Cliente(api.AutorB);
        using var intruso = api.Cliente(api.AutorA);
        var post = await CriarAsync(dono, "Post do autor B", StatusPost.Rascunho);

        using var abrir = await intruso.GetAsync($"/api/v1/posts/id/{post.Id}");
        using var editar = await intruso.PutAsJsonAsync($"/api/v1/posts/{post.Id}", Corpo("Sequestrado", StatusPost.Publicado));
        using var apagar = await intruso.DeleteAsync($"/api/v1/posts/{post.Id}");

        Assert.Equal(
            [HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound],
            [abrir.StatusCode, editar.StatusCode, apagar.StatusCode]);

        var intacto = await dono.GetFromJsonAsync<PostDetalheResponse>($"/api/v1/posts/id/{post.Id}");
        Assert.Equal("Post do autor B", intacto!.Titulo);
        Assert.Equal(StatusPost.Rascunho, intacto.Status);
    }

    [Fact]
    public async Task Visitante_comenta_e_curte_ao_vivo_e_o_admin_oculta_o_comentario()
    {
        using var autor = api.Cliente(api.AutorA);
        using var visitante = api.Cliente();
        using var admin = api.Cliente(api.Admin);
        await using var hub = api.Hub();
        var post = await CriarAsync(autor, "Post comentado", StatusPost.Publicado);
        var comentarios = $"/api/v1/posts/{post.Id}/comentarios";
        var comentado = Esperar<ComentarioResponse>(hub, "ComentarioCriado");
        var curtido = Esperar<int>(hub, "CurtidasAtualizadas");
        await hub.StartAsync();
        await hub.InvokeAsync("Entrar", post.Id);

        (await visitante.PostAsJsonAsync(comentarios, new { autor = "Leitora", conteudo = "Isso me acalmou." }))
            .EnsureSuccessStatusCode();
        (await visitante.PostAsync($"/api/v1/posts/{post.Id}/curtidas", null)).EnsureSuccessStatusCode();

        var aoVivo = await comentado.WaitAsync(Prazo);
        Assert.Equal("Isso me acalmou.", aoVivo.Conteudo);
        Assert.Equal(1, await curtido.WaitAsync(Prazo));
        var lido = await visitante.GetFromJsonAsync<PostDetalheResponse>($"/api/v1/posts/{post.Slug}");
        Assert.Equal(1, lido!.QtdCurtidas);
        Assert.Equal(aoVivo.Id, Assert.Single(await ListarAsync()).Id);

        (await admin.PatchAsync($"{comentarios}/{aoVivo.Id}/ocultar", null)).EnsureSuccessStatusCode();
        Assert.Empty(await ListarAsync());

        async Task<IEnumerable<ComentarioListaResponse>> ListarAsync() =>
            (await visitante.GetFromJsonAsync<Pagina<ComentarioListaResponse>>(comentarios))!.Items;
    }

    [Fact]
    public async Task Previa_de_link_devolve_o_cartao_sem_sair_para_a_internet()
    {
        using var autor = api.Cliente(api.AutorA);

        var previa = await autor.GetFromJsonAsync<LinkPreviewResponse>(
            $"/api/v1/links/preview?url={InternetFalsa.Artigo}");

        Assert.Equal(
            new LinkPreviewResponse(InternetFalsa.Artigo, "Respiração em 4 tempos", null, null, "Site Falso"), previa);
    }

    [Theory]
    [InlineData("http://8.8.4.4/fora", "GET http://8.8.4.4/fora", HttpStatusCode.UnprocessableEntity)]
    [InlineData("https://8.8.4.4/fora", "CONNECT http://8.8.4.4:443", HttpStatusCode.UnprocessableEntity)]
    public async Task Saida_sem_cadastro_e_barrada_e_anotada(string url, string anotado, HttpStatusCode status)
    {
        using var autor = api.Cliente(api.AutorA);

        using var resposta = await autor.GetAsync($"/api/v1/links/preview?url={url}");

        Assert.Equal(status, resposta.StatusCode);
        Assert.Equal([anotado], api.Internet.RetirarSemCadastro());
    }

    [Theory]
    [InlineData(InternetFalsa.Lento)]
    [InlineData(InternetFalsa.Cortado)]
    public async Task Previa_de_pagina_que_nao_termina_de_responder_e_recusada(string url)
    {
        using var autor = api.Cliente(api.AutorA);

        using var resposta = await autor.GetAsync($"/api/v1/links/preview?url={url}");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resposta.StatusCode);
    }

    private static async Task<T> Esperar<T>(HubConnection hub, string evento)
    {
        var chegou = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var assinatura = hub.On<T>(evento, valor => chegou.TrySetResult(valor));
        return await chegou.Task;
    }

    private static async Task<PostResponse> CriarAsync(HttpClient autor, string titulo, StatusPost status)
    {
        var resposta = await autor.PostAsJsonAsync("/api/v1/posts", Corpo(titulo, status));
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<PostResponse>())!;
    }

    private static object Corpo(string titulo, StatusPost status) => new
    {
        titulo,
        imagemCapa = "posts/capa.webp",
        tagIds = Array.Empty<Guid>(),
        status,
        conteudo = new object[] { new { tipo = TipoBloco.Texto, ordem = 1, html = "<p>corpo</p>" } },
    };
}
