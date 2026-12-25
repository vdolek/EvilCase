using System.Text.Json;
using EvilBrains.EvilCase.Api.Client;

namespace EvilBrains.EvilCase.App.Models;

/// <summary>
/// The Problem Details of a rejected request: its <c>title</c> and its field <c>errors</c>.
/// </summary>
internal sealed record ProblemReply(string? Title, IReadOnlyDictionary<string, string[]>? Errors)
{
    private static readonly ProblemReply None = new(Title: null, Errors: null);

    public static ProblemReply Of(ApiException exception)
    {
        try
        {
            return JsonSerializer.Deserialize<ProblemReply>(exception.ResponseBody ?? "", JsonSerializerOptions.Web) ?? None;
        }
        catch (JsonException)
        {
            return None;
        }
    }

    /// <summary>
    /// Whether a field error reads exactly <paramref name="message" />.
    /// </summary>
    public bool HasError(string message)
    {
        return this.Errors?.Values.Any(messages => messages.Contains(message, StringComparer.Ordinal)) == true;
    }
}
