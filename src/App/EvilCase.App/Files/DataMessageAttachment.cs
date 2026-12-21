namespace EvilBrains.EvilCase.App.Files;

/// <summary>
/// An attachment of a data message; <c>IsMain</c> marks the písemnost itself (<c>dmFileMetaType</c> main), not an enclosure or a signature.
/// </summary>
public sealed record DataMessageAttachment(string Name, byte[] Content, bool IsMain) : InnerFile(Name, Content);
