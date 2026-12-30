using System.Net;
using System.Net.Sockets;

namespace PensaComigo.Application.Common;

public static class GuardaSsrf
{
    public static bool EnderecoPermitido(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();

        if (IPAddress.IsLoopback(ip)) return false;

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            return Ipv6Global(ip.GetAddressBytes());

        var b = ip.GetAddressBytes();
        return !(b[0] == 0
                 || b[0] == 10
                 || b[0] == 127
                 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                 || (b[0] == 192 && b[1] == 168)
                 || (b[0] == 169 && b[1] == 254)
                 || (b[0] == 100 && (b[1] & 0xC0) == 64)
                 || (b[0] == 192 && b[1] == 0 && b[2] is (0 or 2))
                 || (b[0] == 198 && b[1] is (18 or 19))
                 || (b[0] == 198 && b[1] == 51 && b[2] == 100)
                 || (b[0] == 203 && b[1] == 0 && b[2] == 113)
                 || b[0] >= 224);
    }

    private static bool Ipv6Global(byte[] b) =>
        (b[0] & 0xE0) == 0x20
        && !(b[0] == 0x20 && b[1] == 0x02)
        && !(b[0] == 0x20 && b[1] == 0x01 && b[2] == 0 && b[3] == 0)
        && !(b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8);
}
