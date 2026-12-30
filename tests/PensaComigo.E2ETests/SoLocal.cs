using Npgsql;

namespace PensaComigo.E2ETests;

/// <summary>Trava: a suíte só fala com esta máquina. Lista exata, porque `localhost.exemplo.com` também começa com localhost.</summary>
public sealed class SoLocal() : DelegatingHandler(new HttpClientHandler { AllowAutoRedirect = false })
{
    private static readonly string[] Locais = ["localhost", "127.0.0.1", "[::1]"];

    public static Uri Exigir(string url)
    {
        var uri = new Uri(url);
        return Locais.Contains(uri.Host)
            ? uri
            : throw new InvalidOperationException($"E2E recusado: o alvo '{uri.Host}' não é localhost.");
    }

    public static string ExigirBanco(string conexao)
    {
        var host = new NpgsqlConnectionStringBuilder(conexao).Host;
        return Locais.Contains(host)
            ? conexao
            : throw new InvalidOperationException($"E2E recusado: o banco '{host}' não é localhost.");
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken ct)
    {
        Exigir(pedido.RequestUri!.AbsoluteUri);
        return base.SendAsync(pedido, ct);
    }
}
