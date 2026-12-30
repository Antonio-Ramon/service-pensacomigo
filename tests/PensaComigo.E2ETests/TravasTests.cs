namespace PensaComigo.E2ETests;

public class TravasTests
{
    [Theory]
    [InlineData("https://api.exemplo.com")]
    [InlineData("http://localhost.exemplo.com")]
    [InlineData("http://127.0.0.1.nip.io")]
    [InlineData("http://localhost@exemplo.com")]
    [InlineData("http://10.0.0.5:5432")]
    public async Task Alvo_que_nao_e_localhost_e_recusado(string url)
    {
        Assert.Throws<InvalidOperationException>(() => SoLocal.Exigir(url));

        using var cliente = new HttpClient(new SoLocal());
        await Assert.ThrowsAsync<InvalidOperationException>(() => cliente.GetAsync(url));
    }

    [Theory]
    [InlineData("Host=db.exemplo.com;Database=postgres")]
    [InlineData("Host=localhost,db.exemplo.com;Database=postgres")]
    [InlineData("Database=postgres")]
    public void Banco_que_nao_e_localhost_e_recusado(string conexao) =>
        Assert.Throws<InvalidOperationException>(() => SoLocal.ExigirBanco(conexao));

    [Theory]
    [InlineData("http://localhost:5001")]
    [InlineData("http://127.0.0.1:5001")]
    [InlineData("http://[::1]:5001")]
    public void Localhost_e_aceito(string url) => Assert.Equal(5001, SoLocal.Exigir(url).Port);
}
