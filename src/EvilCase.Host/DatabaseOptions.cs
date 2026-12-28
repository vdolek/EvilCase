namespace EvilBrains.EvilCase.Host;

internal sealed record DatabaseOptions
{
    public const string Section = "EvilBrains:EvilCase:Database";

    public bool MigrateOnStartup { get; init; } = true;

    public bool SeedSampleData { get; init; }
}
