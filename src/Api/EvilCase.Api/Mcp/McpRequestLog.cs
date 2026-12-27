using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace EvilBrains.EvilCase.Api.Mcp;

/// <summary>
/// Names the tool and the targets of a tool call in the request log. Only a registered tool and the identifiers listed
/// here are taken; every other argument is content.
/// </summary>
internal static class McpRequestLog
{
    private static readonly string[] TargetIds = ["caseId", "parentCaseId", "actId", "fileId", "commentId", "contactId", "labelId"];

    public static McpRequestHandler<CallToolRequestParams, CallToolResult> CallTool(McpRequestHandler<CallToolRequestParams, CallToolResult> next)
    {
        return async (context, token) =>
        {
            var accessor = context.Services!.GetRequiredService<IHttpContextAccessor>();
            var tools = context.Server.ServerOptions.ToolCollection;

            if (accessor.HttpContext is { } httpContext && tools is not null && tools.TryGetPrimitive(context.Params.Name, out var tool))
            {
                httpContext.SetRequestLogValue("McpTool", tool.ProtocolTool.Name);

                foreach (var (name, value) in context.Params.Arguments ?? new Dictionary<string, JsonElement>(StringComparer.Ordinal))
                    AddTargets(httpContext, name, value);
            }

            return await next(context, token);
        };
    }

    /// <summary>
    /// An identifier travels as an argument or as a property of an argument object.
    /// </summary>
    private static void AddTargets(HttpContext httpContext, string name, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in value.EnumerateObject())
                AddTarget(httpContext, property.Name, property.Value);

            return;
        }

        AddTarget(httpContext, name, value);
    }

    private static void AddTarget(HttpContext httpContext, string name, JsonElement value)
    {
        var known = TargetIds.FirstOrDefault(id => string.Equals(id, name, StringComparison.OrdinalIgnoreCase));

        if (known is not null && value.ValueKind == JsonValueKind.String && Guid.TryParse(value.GetString(), CultureInfo.InvariantCulture, out var targetId))
            httpContext.SetRequestLogValue(char.ToUpperInvariant(known[0]) + known[1..], targetId);
    }
}
