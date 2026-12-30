namespace PensaComigo.Domain.Entities;

public class Etapa
{
    public Guid Id { get; set; }
    public int Numero { get; set; }
    public string Titulo { get; set; } = null!;
    public string Descricao { get; set; } = null!;

    public string? Refs { get; set; }
}
