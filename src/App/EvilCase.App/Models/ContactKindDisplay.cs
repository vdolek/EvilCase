using System.Diagnostics;
using EvilBrains.EvilCase.App.Components.Ec;
using EvilBrains.EvilCase.App.Icons;
using EvilBrains.EvilCase.Domain.Contacts;

namespace EvilBrains.EvilCase.App.Models;

public static class ContactKindDisplay
{
    public static IReadOnlyList<EcSelectOption<ContactKind>> Options { get; } =
        [.. Enum.GetValues<ContactKind>().Select(static kind => new EcSelectOption<ContactKind>(kind, Text(kind)) { Icon = Icon(kind), Tone = Tone(kind) })];

    /// <summary>
    /// The choices of the contact list; the first shows every contact.
    /// </summary>
    public static IReadOnlyList<EcSelectOption<ContactKind?>> FilterOptions { get; } =
    [
        new(Value: null, "Vše") { Icon = AppIcons.List },
        .. Enum.GetValues<ContactKind>().Select(static kind => new EcSelectOption<ContactKind?>(kind, ShortText(kind)) { Icon = Icon(kind), Tone = Tone(kind) }),
    ];

    public static string Text(ContactKind kind)
    {
        return kind switch
        {
            ContactKind.Authority => "Úřad nebo soud",
            ContactKind.Official => "Úřední osoba",
            ContactKind.Person => "Člověk",
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The kind in a badge and in the contact list's filter.
    /// </summary>
    public static string ShortText(ContactKind kind)
    {
        return kind == ContactKind.Authority ? "Úřad / soud" : Text(kind);
    }

    public static string Icon(ContactKind kind)
    {
        return kind switch
        {
            ContactKind.Authority => AppIcons.BuildingBank,
            ContactKind.Official => AppIcons.IdBadge,
            ContactKind.Person => AppIcons.User,
            _ => throw new UnreachableException(),
        };
    }

    public static EcBadgeTone Tone(ContactKind kind)
    {
        return kind switch
        {
            ContactKind.Authority => EcBadgeTone.Authority,
            ContactKind.Official => EcBadgeTone.Official,
            ContactKind.Person => EcBadgeTone.Person,
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The suffix behind <c>ec-contact-monogram-{suffix}</c>.
    /// </summary>
    public static string Css(ContactKind kind)
    {
        return kind switch
        {
            ContactKind.Authority => "authority",
            ContactKind.Official => "official",
            ContactKind.Person => "person",
            _ => throw new UnreachableException(),
        };
    }
}
