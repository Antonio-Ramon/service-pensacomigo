using System.ComponentModel.DataAnnotations;

namespace PensaComigo.Web.Visitantes;

public sealed class VisitantesOptions
{
    // Trocar o pepper órfã todos os viewer_hash gravados: quem já curtiu pode curtir de novo.
    [Required]
    [MinLength(32)]
    public string Pepper { get; set; } = "";
}
