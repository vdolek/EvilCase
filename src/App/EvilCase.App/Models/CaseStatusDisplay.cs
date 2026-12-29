using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.App.Components.Ec;
using EvilBrains.EvilCase.App.Icons;
using EvilBrains.EvilCase.Domain.Cases;

namespace EvilBrains.EvilCase.App.Models;

public static class CaseStatusDisplay
{
    public static IReadOnlyList<EcSelectOption<CaseStatus>> Options { get; } =
        [.. Enum.GetValues<CaseStatus>().Select(static status => new EcSelectOption<CaseStatus>(status, Text(status)) { Tone = Tone(status) })];

    /// <summary>
    /// The choices of a case list, in the order of its switch, not the enum's.
    /// </summary>
    public static IReadOnlyList<EcSelectOption<CaseStatusFilter>> FilterOptions { get; } =
    [
        new(CaseStatusFilter.Open, SwitchText(CaseStatusFilter.Open)) { Icon = AppIcons.FolderOpen },
        new(CaseStatusFilter.Active, SwitchText(CaseStatusFilter.Active)) { Tone = Tone(CaseStatus.Active) },
        new(CaseStatusFilter.WaitingOnAuthority, SwitchText(CaseStatusFilter.WaitingOnAuthority)) { Tone = Tone(CaseStatus.WaitingOnAuthority) },
        new(CaseStatusFilter.Closed, SwitchText(CaseStatusFilter.Closed)) { Tone = Tone(CaseStatus.Closed) },
        new(CaseStatusFilter.All, SwitchText(CaseStatusFilter.All)) { Icon = AppIcons.List },
    ];

    public static string Text(CaseStatus status)
    {
        return status switch
        {
            CaseStatus.Active => "Aktivní",
            CaseStatus.WaitingOnAuthority => "Čeká na úřad / soud",
            CaseStatus.Closed => "Uzavřený",
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// A segment of the case list's status switch and an option of its select.
    /// </summary>
    public static string SwitchText(CaseStatusFilter filter)
    {
        return filter switch
        {
            CaseStatusFilter.Open => "Otevřené",
            CaseStatusFilter.All => "Vše",
            CaseStatusFilter.Active => CountText(CaseStatus.Active),
            CaseStatusFilter.WaitingOnAuthority => CountText(CaseStatus.WaitingOnAuthority),
            CaseStatusFilter.Closed => CountText(CaseStatus.Closed),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The label under a count of cases; the closed one reads as a plural.
    /// </summary>
    public static string CountText(CaseStatus status)
    {
        return status switch
        {
            CaseStatus.Active => "Aktivní",
            CaseStatus.WaitingOnAuthority => "Čeká na úřad / soud",
            CaseStatus.Closed => "Uzavřené",
            _ => throw new UnreachableException(),
        };
    }

    public static string Tile(CaseStatus status)
    {
        return status switch
        {
            CaseStatus.Active => "ec-stat-icon-active",
            CaseStatus.WaitingOnAuthority => "ec-stat-icon-waiting",
            CaseStatus.Closed => "ec-stat-icon-closed",
            _ => throw new UnreachableException(),
        };
    }

    public static EcBadgeTone Tone(CaseStatus status)
    {
        return status switch
        {
            CaseStatus.Active => EcBadgeTone.Active,
            CaseStatus.WaitingOnAuthority => EcBadgeTone.Waiting,
            CaseStatus.Closed => EcBadgeTone.Closed,
            _ => throw new UnreachableException(),
        };
    }

    public static string Dot(CaseStatus status)
    {
        return status switch
        {
            CaseStatus.Active => "ec-status-dot-active",
            CaseStatus.WaitingOnAuthority => "ec-status-dot-waiting",
            CaseStatus.Closed => "ec-status-dot-closed",
            _ => throw new UnreachableException(),
        };
    }
}
