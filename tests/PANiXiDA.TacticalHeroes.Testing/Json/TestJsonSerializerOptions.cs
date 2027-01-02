using System.Text.Json;
using System.Text.Json.Serialization;

namespace PANiXiDA.TacticalHeroes.Testing.Json;

public static class TestJsonSerializerOptions
{
    public static JsonSerializerOptions Web { get; } = new(JsonSerializerOptions.Web)
    {
        Converters =
        {
            new PaginationResultJsonConverterFactory(),
            new JsonStringEnumConverter(allowIntegerValues: false)
        }
    };
}
