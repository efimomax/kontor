using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kontor.Lexware.Serialization;

/// <summary>JSON settings matching the Lexware Office API conventions.</summary>
public static class LexwareJson
{
    /// <summary>Options used for every request and response.</summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNameCaseInsensitive = true,
        };
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
