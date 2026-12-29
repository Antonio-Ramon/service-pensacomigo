using System.Net;
using System.Net.Sockets;

namespace PensaComigo.Application.Common;

/// <summary>
/// Guarda de SSRF do preview de link (issue #21): o servidor faz request pra URL escolhida
/// pelo usuário, então IP privado/loopback/link-local é barrado — em TODO salto de redirect.
/// </summary>
public static class GuardaSsrf
{
    public static bool EnderecoPermitido(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();

        if (IPAddress.IsLoopback(ip)) return false;

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            return Ipv6Global(ip.GetAddressBytes());

        var b = ip.GetAddressBytes();
        return !(b[0] == 0                                  // 0.0.0.0/8
                 || b[0] == 10                              // 10/8
                 || b[0] == 127                             // 127/8
                 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)   // 172.16/12
                 || (b[0] == 192 && b[1] == 168)            // 192.168/16
                 || (b[0] == 169 && b[1] == 254)            // 169.254/16 (link-local/metadata)
                 || (b[0] == 100 && (b[1] & 0xC0) == 64)    // 100.64/10 (CGNAT, rede interna de cloud)
                 || (b[0] == 192 && b[1] == 0 && b[2] is (0 or 2)) // 192.0.0/24 e 192.0.2/24
                 || (b[0] == 198 && b[1] is (18 or 19))     // 198.18/15 (benchmark)
                 || (b[0] == 198 && b[1] == 51 && b[2] == 100) // 198.51.100/24 (documentação)
                 || (b[0] == 203 && b[1] == 0 && b[2] == 113)  // 203.0.113/24 (documentação)
                 || b[0] >= 224);                           // multicast e reservada
    }

    // Lista do que PODE, não do que não pode: só 2000::/3 é internet pública. Ficam de fora
    // sozinhos loopback, link-local, unique-local, multicast e o NAT64 (64:ff9b::/96).
    private static bool Ipv6Global(byte[] b) =>
        (b[0] & 0xE0) == 0x20
        && !(b[0] == 0x20 && b[1] == 0x02)                                  // 2002::/16 (6to4, embute IPv4)
        && !(b[0] == 0x20 && b[1] == 0x01 && b[2] == 0 && b[3] == 0)        // 2001::/32 (Teredo, embute IPv4)
        && !(b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8); // 2001:db8::/32 (documentação)
}
