namespace PensaComigo.Application.Imagens;

public static class ImagensPermitidas
{
    public const long TamanhoMaximoBytes = 5 * 1024 * 1024;

    public static readonly Dictionary<string, string> Tipos = new()
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
    };
}
