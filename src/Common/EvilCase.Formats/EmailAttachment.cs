namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// An attachment of an e-mail; <c>IsInline</c> marks a picture the HTML body shows in its text.
/// </summary>
public sealed record EmailAttachment(string Name, long Size, bool IsInline);
