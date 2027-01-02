namespace EvilBrains.EvilCase.Formats;

public sealed record DataMessageEvent(DateTimeOffset? Time, string Description);
