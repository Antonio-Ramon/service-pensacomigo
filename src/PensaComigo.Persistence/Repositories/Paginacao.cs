using Gridify;

namespace PensaComigo.Persistence.Repositories;

internal static class Paginacao
{
    private const int TamanhoMaximo = 100;

    public static void Limitar(this IGridifyQuery consulta, string ordemPadrao)
    {
        consulta.OrderBy = $"{(string.IsNullOrWhiteSpace(consulta.OrderBy) ? ordemPadrao : consulta.OrderBy)},id";
        consulta.PageSize = Math.Min(consulta.PageSize, TamanhoMaximo);
    }
}
