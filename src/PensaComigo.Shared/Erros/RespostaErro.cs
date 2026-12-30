using System.Text.Json.Serialization;

namespace PensaComigo.Shared.Erros;

public record Notificacao(string Key, string Message);

public class RespostaErro
{
    public bool Successed { get; init; }

    public required string Message { get; init; }

    public IReadOnlyList<Notificacao> Notifications { get; init; } = [];

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Debug { get; init; }
}
