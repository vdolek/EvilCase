namespace EvilBrains.EvilCase.Api.Contract.Ai;

public static class AiProblems
{
    public const string Disabled = "AI assistant off";

    public const string DisabledDetail = "Only a model reads a PDF or an image, and the AI assistant is off. An administrator switches it on.";

    public const string KeyMissing = "AI key missing";

    public const string KeyMissingDetail = "The AI assistant is switched on only with a stored key.";

    public const string NoKeyToTestDetail = "No AI key is stored, or it has to be entered again.";

    public const string CapMissingDetail = "The AI assistant is switched on only with a cap above zero.";

    public const string UnknownModelDetail = "The application does not offer the model.";

    public const string KeyRejected = "AI key rejected";

    public const string KeyRejectedDetail = "The AI provider refused the key.";

    public const string ProviderUnavailable = "AI provider unavailable";

    public const string ProviderUnavailableDetail = "The AI provider does not answer. Try again later.";
}
