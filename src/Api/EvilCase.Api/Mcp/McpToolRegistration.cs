using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Api.Schemas;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace EvilBrains.EvilCase.Api.Mcp;

/// <summary>
/// What <c>WithTools</c> does, with the schema options it takes no argument for.
/// </summary>
internal static class McpToolRegistration
{
    public static IMcpServerBuilder WithEvilCaseTools(this IMcpServerBuilder builder, IEnumerable<Type> toolTypes)
    {
        var serializerOptions = SerializerOptions();
        var schemaOptions = new AIJsonSchemaCreateOptions { TransformSchemaNode = WithEnumNames };
        var methods = toolTypes
            .SelectMany(static type => type.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(static method => method.IsDefined(typeof(McpServerToolAttribute)));

        foreach (var method in methods)
        {
            builder.Services.AddSingleton(provider => McpServerTool.Create(
                method,
                target: null,
                new McpServerToolCreateOptions { Services = provider, SerializerOptions = serializerOptions, SchemaCreateOptions = schemaOptions }));
        }

        return builder;
    }

    // The SDK's enum converter would override the one an enum declares.
    private static JsonSerializerOptions SerializerOptions()
    {
        var options = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions);

        foreach (var converter in options.Converters.OfType<JsonStringEnumConverter>().ToList())
            options.Converters.Remove(converter);

        return options;
    }

    private static JsonNode WithEnumNames(AIJsonSchemaCreateContext context, JsonNode node)
    {
        var type = context.TypeInfo.Type;
        var names = EnumSchema.NamesOrDefault(type);
        if (names is null)
            return node;

        // The schema stands inline, so a nullable says null in itself.
        var nullable = Nullable.GetUnderlyingType(type) is not null;
        var schema = node as JsonObject ?? [];
        schema["type"] = nullable ? new JsonArray("string", "null") : "string";
        schema["enum"] = new JsonArray([.. names, .. nullable ? [null] : Array.Empty<JsonNode?>()]);

        return schema;
    }
}
