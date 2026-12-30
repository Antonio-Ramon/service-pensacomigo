using System.ComponentModel.DataAnnotations;

namespace PensaComigo.Web.Storage;

public class SupabaseOptions
{
    [Required]
    public string Url { get; set; } = "";

    [Required]
    public string ServiceRoleKey { get; set; } = "";

    public string Bucket { get; set; } = "imagens";
}
