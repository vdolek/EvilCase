using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol;

namespace EvilBrains.EvilCase.Api.Mcp;

internal static class McpJson
{
    // The SDK's own enum converter takes numbers and overrides the one an enum declares.
    public static JsonSerializerOptions ToolOptions()
    {
        var options = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions);
        options.Converters.Insert(0, new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));

        return options;
    }
}
