using PensaComigo.Evidencia;

namespace PensaComigo.UnitTests.Evidencia;

public sealed class CatracaTests
{
    [Fact]
    public void Aponta_so_o_que_subiu_inclusive_arquivo_novo()
    {
        var antes = Catraca.Ler(["# aumento aceito: X", "CA1 a.cs 2", "CA1 b.cs 3"]);
        var depois = Catraca.Ler(["CA1 a.cs 3", "CA1 b.cs 1", "CA1 c.cs 1"]);

        Assert.Equal(["CA1 a.cs: 2 -> 3", "CA1 c.cs: 0 -> 1"], Catraca.Subiu(antes, depois).Select(m => m.ToString()));
        Assert.Equal(["CA1 b.cs: 1 -> 3"], Catraca.Subiu(depois, antes).Select(m => m.ToString()));
    }
}
