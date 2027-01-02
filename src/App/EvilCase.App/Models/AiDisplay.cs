using System.Diagnostics;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Time;

namespace EvilBrains.EvilCase.App.Models;

internal static class AiDisplay
{
    public static string Provider(AiProvider provider)
    {
        return provider switch
        {
            AiProvider.Anthropic => "Anthropic",
            _ => throw new UnreachableException(),
        };
    }

    public static string Purpose(AiPurpose purpose)
    {
        return purpose switch
        {
            AiPurpose.FileTranscription => "Přepis souborů",
            AiPurpose.TextScreening => "Kontrola pokynů pro AI",
            _ => throw new UnreachableException(),
        };
    }

    public static string Tier(AiModelTier tier)
    {
        return tier switch
        {
            AiModelTier.Fast => "Rychlý model",
            AiModelTier.Strong => "Silný model",
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Why no file is transcribed now although the assistant is on.
    /// </summary>
    public static string TranscriptionStop(AiProviderStop stop)
    {
        return stop switch
        {
            AiProviderStop.KeyRejected => "Přepis stojí. Poskytovatel odmítá API klíč.",
            AiProviderStop.SpendLimitReached => "Přepis stojí. Poskytovatel odmítá požadavky kvůli limitu útraty účtu.",
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// A spend period by Prague clocks, by which it is set: "15. 12. 14:30 – 15. 1. 14:30".
    /// </summary>
    public static string Period(DateTime from, DateTime to)
    {
        return $"{Prague(from, "d. M. H:mm")} – {Prague(to, "d. M. H:mm")}";
    }

    public static string PeriodStart(DateTime moment)
    {
        return Prague(moment, "d. M. yyyy H:mm");
    }

    private static string Prague(DateTime moment, string format)
    {
        return PragueTime.FromUtc(moment).ToString(format, CultureInfo.InvariantCulture);
    }
}
