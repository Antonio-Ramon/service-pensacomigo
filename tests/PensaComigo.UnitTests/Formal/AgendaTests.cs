namespace PensaComigo.UnitTests.Formal;

/// <summary>O verificador contra casos de resposta conhecida: se ele não acha estes, não prova nada.</summary>
public class AgendaTests
{
    [Fact]
    public void Percorre_todas_as_ordens_e_acha_a_soma_perdida()
    {
        var resultado = Agenda.Explorar(agenda =>
        {
            var saldo = 0;
            async Task Somar()
            {
                await agenda.Passo("lê");
                var lido = saldo;
                await agenda.Passo("grava");
                saldo = lido + 1;
            }
            return new([("A", Somar), ("B", Somar)], () => saldo == 2 ? null : $"saldo {saldo}");
        });

        Assert.Equal(6, resultado.Intercalacoes); // 4! / (2! * 2!)
        Assert.Equal("A: lê > B: lê > A: grava > B: grava", resultado.Violacoes["saldo 1"]);
    }

    [Fact]
    public void Acusa_impasse()
    {
        var resultado = Agenda.Explorar(agenda =>
        {
            var travas = new string?[2];
            async Task Travar(string eu, int primeira, int segunda)
            {
                await agenda.Passo("trava 1", () => travas[primeira] is null);
                travas[primeira] = eu;
                await agenda.Passo("trava 2", () => travas[segunda] is null);
                travas[primeira] = null;
            }
            return new([("A", () => Travar("A", 0, 1)), ("B", () => Travar("B", 1, 0))], () => null);
        });

        Assert.Equal(["impasse: todos esperam"], resultado.Violacoes.Keys);
    }

    [Fact]
    public void Recusa_ator_que_espera_fora_do_controle() =>
        Assert.Throws<InvalidOperationException>(() => Agenda.Explorar(_ =>
            new([("A", () => new TaskCompletionSource().Task)], () => null)));
}
