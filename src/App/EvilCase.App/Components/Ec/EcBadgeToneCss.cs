using System.Diagnostics;

namespace EvilBrains.EvilCase.App.Components.Ec;

internal static class EcBadgeToneCss
{
    /// <summary>
    /// The name behind ec-badge-{name} and ec-select-icon-{name}.
    /// </summary>
    public static string Css(this EcBadgeTone tone)
    {
        return tone switch
        {
            EcBadgeTone.Active => "active",
            EcBadgeTone.Waiting => "waiting",
            EcBadgeTone.Closed => "closed",
            EcBadgeTone.Incoming => "incoming",
            EcBadgeTone.Outgoing => "outgoing",
            EcBadgeTone.Authority => "authority",
            EcBadgeTone.Official => "official",
            EcBadgeTone.Person => "person",
            EcBadgeTone.Danger => "danger",
            EcBadgeTone.Signature => "signature",
            EcBadgeTone.FileVersion => "file-version",
            EcBadgeTone.Fresh => "fresh",
            EcBadgeTone.Current => "current",
            _ => throw new UnreachableException(),
        };
    }
}
