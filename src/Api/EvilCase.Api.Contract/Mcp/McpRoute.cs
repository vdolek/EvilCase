namespace EvilBrains.EvilCase.Api.Contract.Mcp;

/// <summary>
/// Shared with the API token boundary and the cross-site check, which treat the MCP endpoint apart from the REST API.
/// </summary>
public static class McpRoute
{
    public const string Path = "/mcp";

    /// <summary>
    /// The largest request: a text of the length write_file_text takes, with the escapes of its characters.
    /// </summary>
    public const long MaxRequestBytes = 1024 * 1024;
}
