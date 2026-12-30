using System.Text.Json.Serialization;

namespace PensaComigo.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatusPost
{
    Rascunho = 0,
    Publicado = 1,

    Agendado = 2,
}
