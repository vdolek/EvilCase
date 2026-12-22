namespace EvilBrains.EvilCase.Api.Contract.Hosting;

/// <summary>
/// The environment the application runs in.
/// </summary>
public sealed record EnvironmentInfo
{
    /// <summary>
    /// <c>Production</c>, <c>Staging</c> or <c>Development</c>.
    /// </summary>
    public required string Name { get; init; }

    public required bool IsProduction { get; init; }
}
