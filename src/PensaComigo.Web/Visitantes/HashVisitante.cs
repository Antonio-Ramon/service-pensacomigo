using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace PensaComigo.Web.Visitantes;

public sealed class HashVisitante(IOptions<VisitantesOptions> opcoes)
{
    private readonly byte[] _pepper = Encoding.UTF8.GetBytes(opcoes.Value.Pepper);

    public string De(HttpContext ctx)
    {
        var bruto = $"{ctx.Connection.RemoteIpAddress}|{ctx.Request.Headers.UserAgent}";

        return Convert.ToHexStringLower(HMACSHA256.HashData(_pepper, Encoding.UTF8.GetBytes(bruto)));
    }
}
