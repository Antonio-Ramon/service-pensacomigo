using MediatR;

namespace PensaComigo.Application.Messaging;

public class FilaDeEventos
{
    private readonly List<INotification> eventos = [];

    public void Adicionar(INotification evento) => eventos.Add(evento);

    public IReadOnlyList<INotification> Drenar()
    {
        var copia = eventos.ToArray();
        eventos.Clear();
        return copia;
    }
}
