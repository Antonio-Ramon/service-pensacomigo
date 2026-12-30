namespace PensaComigo.Application.Common;

public static class JanelaDeslizante
{
    public static List<DateTime>? Registrar(
        IEnumerable<DateTime> carimbos, DateTime agora, TimeSpan janela, int maximo)
    {
        var vigentes = carimbos.Where(c => agora - c < janela).ToList();

        if (vigentes.Count >= maximo) return null;

        vigentes.Add(agora);
        return vigentes;
    }
}
