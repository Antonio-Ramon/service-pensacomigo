using Microsoft.Extensions.Caching.Memory;
using PensaComigo.Application.Common;
using PensaComigo.Domain.Exceptions;

namespace PensaComigo.Application.Comentarios;

public sealed class LimitadorDeComentarios(IMemoryCache cache)
{
    public const int Maximo = 5;
    public static readonly TimeSpan Janela = TimeSpan.FromMinutes(1);

    private readonly Lock _trava = new();

    public void Registrar(string visitante)
    {
        var chave = $"comentarios:{visitante}";

        lock (_trava)
        {
            var carimbos = JanelaDeslizante.Registrar(
                               cache.Get<List<DateTime>>(chave) ?? [],
                               DateTime.UtcNow, Janela, Maximo)
                           ?? throw new MuitasRequisicoesException(
                               $"Limite de {Maximo} comentários por minuto atingido. Aguarde um pouco.");

            cache.Set(chave, carimbos, Janela);
        }
    }
}
