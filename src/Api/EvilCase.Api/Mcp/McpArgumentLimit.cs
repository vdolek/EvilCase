using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace EvilBrains.EvilCase.Api.Mcp;

/// <summary>
/// Only write_file_text takes an argument over the size REST takes for a request, so no tool stores what REST could not edit.
/// </summary>
internal static class McpArgumentLimit
{
    private const int MaxLength = 64 * 1024;

    public static McpRequestHandler<CallToolRequestParams, CallToolResult> CallTool(McpRequestHandler<CallToolRequestParams, CallToolResult> next)
    {
        return async (context, token) => IsTooLarge(context.Params)
            ? new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = "Arguments too large: The arguments must not exceed 64 kB." }] }
            : await next(context, token);
    }

    public static bool IsTooLarge(CallToolRequestParams call)
    {
        return !string.Equals(call.Name, FileTextTools.WriteFileTextName, StringComparison.Ordinal)
            && call.Arguments?.Values.Sum(static argument => (long)argument.GetRawText().Length) > MaxLength;
    }
}
