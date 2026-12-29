using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using PensaComigo.Application.Auth;
using PensaComigo.Domain.Entities;

namespace PensaComigo.IntegrationTests;

/// <summary>Mantém o FEATURE_MAP.md verdadeiro: rotas, acesso, pastas e testes citados existem.</summary>
public partial class MapaDeFuncionalidadesTests(PensaComigoApiFactory factory) : IClassFixture<PensaComigoApiFactory>
{
    private sealed record Rota(string Metodo, string Caminho, string Acesso);

    private static readonly string Raiz = AcharRaiz();
    private static readonly string[] Mapa = File.ReadAllLines(Path.Combine(Raiz, "FEATURE_MAP.md"));

    [Fact]
    public void Rotas_e_acessos_do_codigo_batem_com_o_mapa()
    {
        var codigo = RotasDoCodigo().Select(Descrever).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var mapa = RotasDoMapa().Select(Descrever).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.NotEmpty(codigo);
        SemFalhas([
            .. codigo.Except(mapa, StringComparer.OrdinalIgnoreCase).Select(r => $"no código, fora do mapa: {r}"),
            .. mapa.Except(codigo, StringComparer.OrdinalIgnoreCase).Select(r => $"no mapa, fora do código: {r}"),
        ]);
    }

    [Fact]
    public async Task Rota_protegida_sem_token_responde_401()
    {
        var protegidas = RotasDoMapa().Where(r => r.Acesso != "público").ToList();

        Assert.NotEmpty(protegidas);
        await EsperarStatusAsync(factory.CreateClient(), protegidas, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Rota_de_admin_com_usuario_comum_responde_403()
    {
        var deAdmin = RotasDoMapa().Where(r => r.Acesso == "admin").ToList();

        Assert.NotEmpty(deAdmin);
        await EsperarStatusAsync(ClienteComum(), deAdmin, HttpStatusCode.Forbidden);
    }

    [Fact]
    public void Funcionalidades_citam_pastas_e_testes_que_existem()
    {
        var funcionalidades = Tabela("Funcionalidades");
        var testes = Directory.EnumerateFiles(Path.Combine(Raiz, "tests"), "*Tests.cs", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension).ToHashSet();

        var ids = funcionalidades.Select(f => f[0]).ToHashSet();
        var idsComRota = Tabela("Rotas").Select(r => r[0]).ToHashSet();

        SemFalhas([
            .. funcionalidades.Where(f => Codigos(f[2]).Length == 0 || Codigos(f[3]).Length == 0)
                .Select(f => $"sem pasta ou sem teste: {f[0]}"),
            .. funcionalidades.SelectMany(f => Codigos(f[2])).Where(p => !Directory.Exists(Path.Combine(Raiz, p)))
                .Select(p => $"pasta não existe: {p}"),
            .. funcionalidades.SelectMany(f => Codigos(f[3])).Where(t => !testes.Contains(t))
                .Select(t => $"teste não existe: {t}"),
            .. idsComRota.Except(ids).Select(id => $"rota com id sem funcionalidade: {id}"),
            .. ids.Except(idsComRota).Select(id => $"funcionalidade sem rota: {id}"),
        ]);
    }

    private IEnumerable<Rota> RotasDoCodigo() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(e =>
            {
                var caminho = "/" + e.RoutePattern.RawText!.Trim('/');
                // O hub publica também o /negotiate; para quem lê o mapa é uma coisa só.
                if (e.Metadata.GetMetadata<HubMetadata>() is not null)
                    return [new Rota("HUB", caminho.Replace("/negotiate", ""), AcessoDe(e))];

                var metodos = e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["QUALQUER"];
                return metodos.Select(m => new Rota(m, caminho, AcessoDe(e)));
            });

    private static string AcessoDe(RouteEndpoint endpoint)
    {
        // Mesma precedência do ASP.NET Core: AllowAnonymous vence qualquer Authorize.
        if (endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null) return "público";

        var exigencias = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
        if (exigencias.Count == 0) return "NÃO DECLARADO";

        var politica = exigencias.Select(a => a.Policy).FirstOrDefault(p => p is not null);
        return politica?.ToLowerInvariant() ?? "logado";
    }

    private static IEnumerable<Rota> RotasDoMapa() =>
        Tabela("Rotas").Select(c => new Rota(c[1], Codigos(c[2]).Single(), c[3]));

    private static async Task EsperarStatusAsync(HttpClient client, List<Rota> rotas, HttpStatusCode esperado)
    {
        var falhas = new List<string>();
        foreach (var rota in rotas)
        {
            var url = Parametro().Replace(rota.Caminho, Guid.NewGuid().ToString());
            using var resposta = await client.SendAsync(new HttpRequestMessage(new HttpMethod(rota.Metodo), url));
            if (resposta.StatusCode != esperado)
                falhas.Add($"{Descrever(rota)}: esperado {(int)esperado}, veio {(int)resposta.StatusCode}");
        }

        SemFalhas(falhas);
    }

    private HttpClient ClienteComum()
    {
        using var scope = factory.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<IJwtTokenGenerator>().Gerar(new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = "Leitor Comum",
            Email = "comum@teste.com",
            ImagemUrl = "https://exemplo.com/foto.png",
            IsAdmin = false,
        });

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static List<string[]> Tabela(string titulo) =>
        Mapa.SkipWhile(l => l != $"## {titulo}").Skip(1)
            .TakeWhile(l => !l.StartsWith("## "))
            .Where(l => l.StartsWith("| `"))
            .Select(l => l.Trim('|').Split('|').Select(c => c.Trim()).ToArray())
            .ToList();

    private static string[] Codigos(string celula) =>
        Codigo().Matches(celula).Select(m => m.Groups[1].Value).ToArray();

    private static string Descrever(Rota r) => $"{r.Metodo} {r.Caminho} ({r.Acesso})";

    private static void SemFalhas(IReadOnlyCollection<string> falhas) =>
        Assert.True(falhas.Count == 0, "FEATURE_MAP.md:\n" + string.Join("\n", falhas));

    private static string AcharRaiz()
    {
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);
        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "FEATURE_MAP.md"))) pasta = pasta.Parent;
        return pasta?.FullName ?? throw new InvalidOperationException("FEATURE_MAP.md não encontrado acima dos testes.");
    }

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex Codigo();

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex Parametro();
}
