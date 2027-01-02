namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// An attachment of an e-mail with its content; an attached message is a message file of its own.
/// </summary>
public sealed record EmailAttachmentFile(string Name, byte[] Content) : InnerFile(Name, Content);
