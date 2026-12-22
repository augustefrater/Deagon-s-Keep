using System.Text.Json;
using System.Text.Json.Serialization;

namespace DragonsKeep.Api.Tests.Infrastructure;

/// <summary>Mêmes réglages JSON que l'API (Program.cs), pour relire ses réponses dans les tests.</summary>
internal static class ApiJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };
}
