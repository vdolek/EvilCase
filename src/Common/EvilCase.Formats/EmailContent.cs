namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// An e-mail as its reader reads it: the message with its plain text body, empty where it has none, and the HTML body.
/// </summary>
public sealed record EmailContent(EmailPreview Message, string? Html);
