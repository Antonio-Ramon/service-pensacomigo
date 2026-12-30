using System.Net;
using PensaComigo.Application.Common;

namespace PensaComigo.UnitTests.Common;

public class GuardaSsrfTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.0.10")]
    [InlineData("169.254.169.254")]
    [InlineData("0.0.0.0")]
    [InlineData("::1")]
    [InlineData("fe80::1")]
    [InlineData("fd00::1")]
    [InlineData("::ffff:127.0.0.1")]
    public void Endereco_interno_e_bloqueado(string ip) =>
        Assert.False(GuardaSsrf.EnderecoPermitido(IPAddress.Parse(ip)));

    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("172.32.0.1")]
    [InlineData("2606:4700::1111")]
    public void Endereco_publico_passa(string ip) =>
        Assert.True(GuardaSsrf.EnderecoPermitido(IPAddress.Parse(ip)));
}
