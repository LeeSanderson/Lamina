using System.Text.Json;

namespace Folio.Events;

// Changes to the records are additive only; a breaking change is a new event type.
public static class FolioJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };
}
