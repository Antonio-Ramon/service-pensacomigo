using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PensaComigo.Application.Auth;
using PensaComigo.Application.Imagens.Enviar;
using PensaComigo.Application.Storage;
using PensaComigo.Persistence;

namespace PensaComigo.IntegrationTests;

public class ImagensTests(PensaComigoApiFactory factory) : IClassFixture<PensaComigoApiFactory>
{
    private const string Rota = "/api/v1/imagens";

    [Fact]
    public async Task Sem_token_devolve_401()
    {
        var client = factory.CreateClient();

        var resp = await client.PostAsync(Rota, Multipart("capa.png"));

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Autor_sobe_imagem_e_recebe_path_da_propria_pasta()
    {
        var (client, autorId) = await ClienteAutenticadoAsync();

        var resp = await client.PostAsync(Rota, Multipart("Minha Foto.PNG"));

        resp.EnsureSuccessStatusCode();
        var corpo = await resp.Content.ReadFromJsonAsync<ImagemResponse>();
        Assert.StartsWith($"posts/{autorId}/", corpo!.Path);
        Assert.EndsWith(".png", corpo.Path);
        Assert.Equal($"{StorageFake.Prefixo}{corpo.Path}", corpo.Url);
        Assert.Equal("image/png", StorageFake.UltimoContentType);
    }

    [Fact]
    public async Task Extensao_nao_permitida_devolve_422()
    {
        var (client, _) = await ClienteAutenticadoAsync();

        var resp = await client.PostAsync(Rota, Multipart("payload.svg"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    [Fact]
    public async Task Arquivo_vazio_devolve_422()
    {
        var (client, _) = await ClienteAutenticadoAsync();

        var resp = await client.PostAsync(Rota, Multipart("capa.png", conteudo: ""));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }

    private static MultipartFormDataContent Multipart(string nomeArquivo, string conteudo = "bytes-de-imagem")
    {
        var arquivo = new ByteArrayContent(Encoding.UTF8.GetBytes(conteudo));
        arquivo.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return new MultipartFormDataContent { { arquivo, "arquivo", nomeArquivo } };
    }

    private async Task<(HttpClient Client, Guid AutorId)> ClienteAutenticadoAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PensaComigoDbContext>();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenGenerator>();
        var autor = await db.Usuarios.FirstAsync(u => u.Nome == "Antonio Ramon");

        var client = factory
            .WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddScoped<IStorage, StorageFake>()))
            .CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", jwt.Gerar(autor));

        return (client, autor.Id);
    }

    private sealed class StorageFake : IStorage
    {
        public const string Prefixo = "https://fake.storage/publica/";
        public static string? UltimoContentType;

        public Task<string> EnviarAsync(string path, Stream conteudo, string contentType, CancellationToken ct)
        {
            UltimoContentType = contentType;
            return Task.FromResult(Prefixo + path);
        }
    }
}
