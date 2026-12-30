using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PensaComigo.Domain.Entities;
using PensaComigo.Persistence;
using PensaComigo.Web.Auth;
using Testcontainers.PostgreSql;

namespace PensaComigo.E2ETests;

/// <summary>
/// A API de verdade: o executável em outro processo, com Kestrel, porta livre e Postgres descartável.
/// Nada é trocado na injeção de dependência; o que é falso fica do lado de fora (internet e sessão).
/// </summary>
public sealed class ApiReal : IAsyncLifetime, IDisposable
{
    private const string Aviso = "Now listening on: ";

    // O ambiente do filho começa vazio: só o necessário para o dotnet rodar atravessa.
    private static readonly string[] Herdadas = ["PATH", "SystemRoot", "TEMP", "TMP", "TMPDIR", "HOME", "DOTNET_ROOT"];

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
    private readonly ConcurrentQueue<string> _log = new();
    private readonly Process _processo = new();
    private readonly Dictionary<string, string?> _config = new()
    {
        ["Jwt:Key"] = "chave-de-teste-com-mais-de-32-bytes-para-hs256!!",
        ["Jwt:Issuer"] = "pensacomigo-e2e",
        ["Jwt:Audience"] = "pensacomigo-e2e",
        ["Visitantes:Pepper"] = "pepper-de-teste-com-32-caracteres!",
        // `.invalid` nunca resolve (RFC 2606): se o proxy falso falhar, ainda assim não sai.
        ["Supabase:Url"] = "https://supabase.invalid",
        ["Supabase:ServiceRoleKey"] = "chave-de-teste",
        ["Google:ClientId"] = "cliente-de-teste",
        ["Google:ClientSecret"] = "segredo-de-teste",
    };

    private Uri _endereco = null!;

    public InternetFalsa Internet { get; } = new();
    public Usuario AutorA { get; } = NovoUsuario("Autor A", admin: false);
    public Usuario AutorB { get; } = NovoUsuario("Autor B", admin: false);
    public Usuario Admin { get; } = NovoUsuario("Admin", admin: true);

    public string Log => string.Join('\n', _log.TakeLast(60));

    public async Task InitializeAsync()
    {
        SoLocal.Exigir($"http://{_postgres.Hostname}"); // DOCKER_HOST pode apontar para outra máquina
        await _postgres.StartAsync();
        _config["ConnectionStrings:Default"] = SoLocal.ExigirBanco(_postgres.GetConnectionString());

        await using (var db = new PensaComigoDbContext(new DbContextOptionsBuilder<PensaComigoDbContext>()
            .UseNpgsql(_config["ConnectionStrings:Default"]).Options))
        {
            await db.Database.MigrateAsync();
            db.Usuarios.AddRange(AutorA, AutorB, Admin);
            await db.SaveChangesAsync();
        }

        _endereco = SoLocal.Exigir(await SubirProcessoAsync(await Internet.SubirAsync()));
    }

    /// <summary>Sessão de teste: o gerador de token da própria API, com a chave de teste. Sem usuário, é visitante.</summary>
    public HttpClient Cliente(Usuario? usuario = null)
    {
        var cliente = new HttpClient(new SoLocal()) { BaseAddress = _endereco };
        // O visitante é IP + User-Agent: um valor por cliente evita dividir curtida e limite de comentário.
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd($"e2e/{Guid.NewGuid():N}");
        if (usuario is not null)
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(_config).Build();
            cliente.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", new JwtTokenGenerator(config).Gerar(usuario));
        }

        return cliente;
    }

    public HubConnection Hub() => new HubConnectionBuilder().WithUrl(new Uri(_endereco, "/hubs/tempo-real")).Build();

    private async Task<string> SubirProcessoAsync(string proxy)
    {
        var inicio = _processo.StartInfo;
        inicio.FileName = "dotnet";
        inicio.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "PensaComigo.Web.dll"));
        inicio.WorkingDirectory = AppContext.BaseDirectory;
        inicio.RedirectStandardOutput = true;
        inicio.RedirectStandardError = true;

        inicio.Environment.Clear();
        foreach (var nome in Herdadas)
            if (Environment.GetEnvironmentVariable(nome) is { } valor) inicio.Environment[nome] = valor;
        foreach (var (chave, valor) in _config) inicio.Environment[chave.Replace(":", "__")] = valor;
        inicio.Environment["ASPNETCORE_ENVIRONMENT"] = "E2E"; // fora de Development: não lê user-secrets
        inicio.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        inicio.Environment["HTTP_PROXY"] = proxy;
        inicio.Environment["HTTPS_PROXY"] = proxy;

        var ouvindo = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Anotar(string? linha)
        {
            if (linha is null) return;
            _log.Enqueue(linha);
            if (linha.Split(Aviso) is [_, var url]) ouvindo.TrySetResult(url.Trim());
        }

        _processo.OutputDataReceived += (_, e) => Anotar(e.Data);
        _processo.ErrorDataReceived += (_, e) => Anotar(e.Data);
        _processo.Start();
        _processo.BeginOutputReadLine();
        _processo.BeginErrorReadLine();

        await Task.WhenAny(ouvindo.Task, _processo.WaitForExitAsync(), Task.Delay(TimeSpan.FromSeconds(60)));
        return ouvindo.Task.IsCompleted
            ? await ouvindo.Task
            : throw new InvalidOperationException($"A API não subiu:\n{Log}");
    }

    public async Task DisposeAsync()
    {
        // Sem endereço, o processo pode nem ter começado.
        if (_endereco is not null && !_processo.HasExited)
        {
            _processo.Kill(entireProcessTree: true);
            await _processo.WaitForExitAsync();
        }

        await Internet.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public void Dispose() => _processo.Dispose();

    private static Usuario NovoUsuario(string nome, bool admin) => new()
    {
        Id = Guid.NewGuid(),
        Nome = nome,
        Email = $"{Guid.NewGuid():N}@e2e.invalid",
        ImagemUrl = "https://e2e.invalid/foto.png",
        IsAdmin = admin,
    };
}
