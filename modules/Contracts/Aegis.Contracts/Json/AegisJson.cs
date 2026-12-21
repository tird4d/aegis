using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aegis.Contracts.Json;

// One JSON format for every document we store: camelCase names, enums as text,
// e.g. {"claimId": "...", "peril": "Water"}. Writers and readers must use the same format.
public static class AegisJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}
