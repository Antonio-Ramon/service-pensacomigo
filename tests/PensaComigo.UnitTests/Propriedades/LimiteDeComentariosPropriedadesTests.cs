using CsCheck;
using Microsoft.Extensions.Caching.Memory;
using PensaComigo.Application.Comentarios;
using PensaComigo.Application.Common;
using PensaComigo.Domain.Exceptions;

namespace PensaComigo.UnitTests.Propriedades;

public class LimiteDeComentariosPropriedadesTests
{
    private static readonly TimeSpan Janela = TimeSpan.FromMinutes(1);

    /// <summary>Modelo: aceita se, e só se, há menos de 5 aceitos no último minuto.</summary>
    [Fact]
    public void Aceita_so_quando_ha_menos_de_5_no_ultimo_minuto() =>
        Gen.Int[0, 30_000].Array[1, 40].Sample(intervalos =>
        {
            var agora = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var aceitos = new List<DateTime>();
            List<DateTime> carimbos = [];

            foreach (var ms in intervalos)
            {
                agora = agora.AddMilliseconds(ms);
                var cabe = aceitos.Count(a => a > agora - Janela) < 5;

                var novos = JanelaDeslizante.Registrar(carimbos, agora, Janela, 5);
                if (novos is not null != cabe) return false;
                if (novos is null) continue;

                carimbos = novos;
                aceitos.Add(agora);
            }
            return true;
        }, iter: 10_000);

    [Fact]
    public void Chamadas_simultaneas_nunca_passam_do_limite() =>
        Gen.Int[6, 24].Sample(chamadas =>
        {
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var limitador = new LimitadorDeComentarios(cache);
            using var largada = new Barrier(chamadas);
            var aceitas = 0;

            // Thread própria, não Task: com o pool cheio a barreira esperaria para sempre.
            var threads = Enumerable.Range(0, chamadas).Select(_ => new Thread(() =>
            {
                largada.SignalAndWait();
                try { limitador.Registrar("visitante"); Interlocked.Increment(ref aceitas); }
                catch (MuitasRequisicoesException) { }
            })).ToList();
            threads.ForEach(t => t.Start());
            threads.ForEach(t => t.Join());

            return aceitas == LimitadorDeComentarios.Maximo;
        }, iter: 200, threads: 1);
}
