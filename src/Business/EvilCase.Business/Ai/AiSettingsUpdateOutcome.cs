namespace EvilBrains.EvilCase.Business.Ai;

public enum AiSettingsUpdateOutcome
{
    Updated = 0,

    KeyMissing = 1,

    CapMissing = 2,

    UnknownFastModel = 3,

    UnknownStrongModel = 4,
}
