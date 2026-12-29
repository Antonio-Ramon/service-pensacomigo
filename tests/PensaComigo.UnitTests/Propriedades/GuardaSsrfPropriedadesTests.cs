using System.Buffers.Binary;
using System.Net;
using CsCheck;
using PensaComigo.Application.Common;

namespace PensaComigo.UnitTests.Propriedades;

public class GuardaSsrfPropriedadesTests
{
    // Faixas dos registros IANA "special-purpose", mais multicast (224/4) e reservada (240/4).
    private static readonly IPNetwork[] InternasV4 =
    [
        .. new[]
        {
            "0.0.0.0/8", "10.0.0.0/8", "100.64.0.0/10", "127.0.0.0/8", "169.254.0.0/16", "172.16.0.0/12",
            "192.0.0.0/24", "192.0.2.0/24", "192.168.0.0/16", "198.18.0.0/15", "198.51.100.0/24",
            "203.0.113.0/24", "224.0.0.0/4", "240.0.0.0/4",
        }.Select(IPNetwork.Parse),
    ];

    private static readonly IPNetwork[] InternasV6 =
    [
        .. new[]
        {
            "::/96", "64:ff9b::/96", "64:ff9b:1::/48", "100::/64", "2001::/32", "2001:db8::/32",
            "2002::/16", "fc00::/7", "fe80::/10", "fec0::/10", "ff00::/8",
        }.Select(IPNetwork.Parse),
    ];

    private static readonly Gen<IPAddress> V4 = Gen.Byte.Array[4].Select(b => new IPAddress(b));

    private static Gen<IPAddress> Dentro(IPNetwork rede)
    {
        var prefixo = rede.BaseAddress.GetAddressBytes();
        return Gen.Byte.Array[prefixo.Length].Select(sorteado =>
        {
            var ip = new byte[prefixo.Length];
            for (var i = 0; i < ip.Length; i++)
            {
                var fixos = Math.Clamp(rede.PrefixLength - i * 8, 0, 8);
                var mascara = (byte)(0xFF << (8 - fixos));
                ip[i] = (byte)((prefixo[i] & mascara) | (sorteado[i] & ~mascara));
            }
            return new IPAddress(ip);
        });
    }

    private static readonly Gen<IPAddress> InternoV4 = Gen.OneOf([.. InternasV4.Select(Dentro)]);

    // O IP logo antes e o logo depois de cada faixa: sorteio puro quase nunca cai na borda.
    private static readonly IPAddress[] VizinhosV4 =
    [
        .. InternasV4.SelectMany(rede =>
        {
            var inicio = BinaryPrimitives.ReadUInt32BigEndian(rede.BaseAddress.GetAddressBytes());
            var fim = inicio + (uint)((1L << (32 - rede.PrefixLength)) - 1);
            return new[] { unchecked(inicio - 1), unchecked(fim + 1) };
        }).Select(n =>
        {
            var b = new byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(b, n);
            return new IPAddress(b);
        }),
    ];

    [Fact]
    public void Todo_ip_de_faixa_interna_e_bloqueado() =>
        Gen.OneOf(InternoV4, Gen.OneOf([.. InternasV6.Select(Dentro)]))
            .Sample(ip => !GuardaSsrf.EnderecoPermitido(ip), iter: 50_000);

    [Fact]
    public void Ipv4_interno_mapeado_em_ipv6_e_bloqueado() =>
        InternoV4.Sample(ip => !GuardaSsrf.EnderecoPermitido(ip.MapToIPv6()), iter: 10_000);

    [Fact]
    public void Ipv4_publico_passa_puro_ou_mapeado() =>
        Gen.OneOf(V4, Gen.Int[0, VizinhosV4.Length - 1].Select(i => VizinhosV4[i])).Where(ip => !InternasV4.Any(r => r.Contains(ip)))
            .Sample(ip => GuardaSsrf.EnderecoPermitido(ip) && GuardaSsrf.EnderecoPermitido(ip.MapToIPv6()), iter: 50_000);

    [Fact]
    public void Ipv6_global_passa() =>
        Dentro(IPNetwork.Parse("2000::/3")).Where(ip => !InternasV6.Any(r => r.Contains(ip)))
            .Sample(GuardaSsrf.EnderecoPermitido, iter: 10_000);
}
