using PensaComigo.Domain.Enums;

namespace PensaComigo.Domain.ValueObjects;

public class Bloco
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public TipoBloco Tipo { get; set; }
    public int Ordem { get; set; }

    public string? Html { get; set; }

    public string? ImagemPath { get; set; }
    public string? ImagemUrl { get; set; }
    public string? Alt { get; set; }
    public double? AspectRatio { get; set; }

    public string? LinkUrl { get; set; }
    public string? LinkTitulo { get; set; }
    public string? LinkDescricao { get; set; }
    public string? LinkThumbnail { get; set; }
    public string? LinkSiteName { get; set; }
}