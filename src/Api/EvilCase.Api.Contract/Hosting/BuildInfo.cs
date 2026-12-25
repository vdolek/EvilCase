using System.Reflection;

namespace EvilBrains.EvilCase.Api.Contract.Hosting;

/// <summary>
/// The build the application comes from. The host and the frontend come from one build.
/// </summary>
public sealed record BuildInfo
{
    public static BuildInfo Current { get; } = ReadCurrent();

    public required string Version { get; init; }

    /// <summary>
    /// The full hash; null where the build ran outside a repository.
    /// </summary>
    public string? Commit { get; init; }

    /// <summary>
    /// UTC; null in a local build.
    /// </summary>
    public DateTime? CommittedAt { get; init; }

    /// <summary>
    /// UTC; null in a local build.
    /// </summary>
    public DateTime? BuiltAt { get; init; }

    private static BuildInfo ReadCurrent()
    {
        var assembly = typeof(BuildInfo).Assembly;

        // The SDK joins the version and the commit with a plus.
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+', 2);

        var dates = assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Where(static metadata => metadata.Key is nameof(CommittedAt) or nameof(BuiltAt))
            .ToDictionary(
                static metadata => metadata.Key,
                static metadata => DateTime.Parse(metadata.Value!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                StringComparer.Ordinal);

        return new BuildInfo
        {
            Version = version[0],
            Commit = version.ElementAtOrDefault(1),
            CommittedAt = dates.TryGetValue(nameof(CommittedAt), out var committedAt) ? committedAt : null,
            BuiltAt = dates.TryGetValue(nameof(BuiltAt), out var builtAt) ? builtAt : null,
        };
    }
}
