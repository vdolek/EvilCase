namespace EvilBrains.EvilCase.Api.Contract.Ai;

/// <summary>
/// Shared with the API token boundary, which keeps a token away from the settings, the key and the spend.
/// </summary>
public static class AiRoute
{
    /// <summary>
    /// Relative, as the client generator requires.
    /// </summary>
    public const string Template = "api/ai";

    public const string Path = "/" + Template;
}
