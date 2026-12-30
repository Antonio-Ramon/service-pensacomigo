using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace PensaComigo.E2ETests;

/// <summary>
/// Proxy HTTP em localhost: a API recebe o endereço em HTTP_PROXY/HTTPS_PROXY, então toda saída
/// por HttpClient cai aqui. Destino sem cadastro responde 501 e reprova o teste que o provocou.
/// </summary>
public sealed class InternetFalsa : IAsyncDisposable
{
    // IP público literal: passa pela guarda de SSRF real sem consultar DNS.
    public const string Artigo = "http://8.8.8.8/artigo";

    public const string Lento = "http://8.8.8.8/lento";
    public const string Cortado = "http://8.8.8.8/cortado";

    private readonly ConcurrentQueue<string> _semCadastro = new();
    private readonly WebApplication _app;

    public InternetFalsa()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _app = builder.Build();
        _app.Run(ResponderAsync);
    }

    public async Task<string> SubirAsync()
    {
        await _app.StartAsync();
        return _app.Urls.Single();
    }

    /// <summary>Devolve e esvazia a lista de destinos que a API procurou sem cadastro.</summary>
    public List<string> RetirarSemCadastro()
    {
        var destinos = new List<string>();
        while (_semCadastro.TryDequeue(out var destino)) destinos.Add(destino);
        return destinos;
    }

    private Task ResponderAsync(HttpContext ctx)
    {
        var destino = $"{ctx.Request.Method} {ctx.Request.Scheme}://{ctx.Request.Host}{ctx.Request.Path}";
        if (destino == $"GET {Lento}")
            return Task.Delay(TimeSpan.FromSeconds(8), ctx.RequestAborted);

        if (destino == $"GET {Cortado}")
            return CortarAsync(ctx);

        if (destino == $"GET {Artigo}")
        {
            ctx.Response.ContentType = "text/html; charset=utf-8";
            return ctx.Response.WriteAsync("""
                <html><head>
                <meta property="og:title" content="Respiração em 4 tempos">
                <meta property="og:site_name" content="Site Falso">
                </head></html>
                """);
        }

        _semCadastro.Enqueue(destino);
        ctx.Response.StatusCode = StatusCodes.Status501NotImplemented;
        return Task.CompletedTask;
    }

    private static async Task CortarAsync(HttpContext ctx)
    {
        ctx.Response.ContentType = "text/html";
        ctx.Response.ContentLength = 1000;
        await ctx.Response.WriteAsync("<html>");
        await ctx.Response.Body.FlushAsync();
        ctx.Abort();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}
