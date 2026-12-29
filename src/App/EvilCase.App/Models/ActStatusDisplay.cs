using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.App.Components.Ec;
using EvilBrains.EvilCase.App.Icons;
using EvilBrains.EvilCase.Domain.Acts;

namespace EvilBrains.EvilCase.App.Models;

public static class ActStatusDisplay
{
    public static IReadOnlyList<EcSelectOption<ActStatusFilter>> FilterOptions { get; } =
    [
        new(ActStatusFilter.All, FilterText(ActStatusFilter.All)) { Icon = AppIcons.List },
        new(ActStatusFilter.None, FilterText(ActStatusFilter.None)) { Icon = AppIcons.CircleDashed },
        new(ActStatusFilter.InProgress, FilterText(ActStatusFilter.InProgress)) { Icon = Icon(ActStatus.InProgress), Tone = Tone(ActStatus.InProgress) },
        new(ActStatusFilter.Sent, FilterText(ActStatusFilter.Sent)) { Icon = Icon(ActStatus.Sent), Tone = Tone(ActStatus.Sent) },
    ];

    public static string Text(ActStatus status)
    {
        return status switch
        {
            ActStatus.InProgress => "Rozpracováno",
            ActStatus.Sent => "Odesláno",
            _ => throw new UnreachableException(),
        };
    }

    public static string FilterText(ActStatusFilter filter)
    {
        return filter switch
        {
            ActStatusFilter.All => "Vše",
            ActStatusFilter.None => "Bez stavu",
            ActStatusFilter.InProgress => Text(ActStatus.InProgress),
            ActStatusFilter.Sent => Text(ActStatus.Sent),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The name behind the segment ids of the status field.
    /// </summary>
    public static string Css(ActStatus status)
    {
        return status switch
        {
            ActStatus.InProgress => "in-progress",
            ActStatus.Sent => "sent",
            _ => throw new UnreachableException(),
        };
    }

    public static string Icon(ActStatus status)
    {
        return status switch
        {
            ActStatus.InProgress => AppIcons.Pencil,
            ActStatus.Sent => AppIcons.Check,
            _ => throw new UnreachableException(),
        };
    }

    public static EcBadgeTone Tone(ActStatus status)
    {
        return status switch
        {
            ActStatus.InProgress => EcBadgeTone.Waiting,
            ActStatus.Sent => EcBadgeTone.Closed,
            _ => throw new UnreachableException(),
        };
    }
}
