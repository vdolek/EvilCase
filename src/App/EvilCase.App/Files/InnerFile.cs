namespace EvilBrains.EvilCase.App.Files;

/// <summary>
/// A file the preview opens from inside another: an attachment of a data message or an entry of an archive. The name is
/// safe to save under.
/// </summary>
public abstract record InnerFile(string Name, byte[] Content);
