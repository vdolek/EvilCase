namespace EvilBrains.EvilCase.Api.Contract.Ai;

public static class AiLimits
{
    public const int MinKeyLength = 16;

    public const int MaxKeyLength = 256;

    /// <summary>
    /// USD.
    /// </summary>
    public const int MaxMonthlyCap = 100_000;

    public const string EarliestPeriod = "2000-01-01";

    public const string LatestPeriod = "2100-01-01";

    /// <summary>
    /// Mirrors the <c>MaxLength</c> of the models in <c>TenantAiSettings</c>.
    /// </summary>
    public const int MaxModelLength = 128;
}
