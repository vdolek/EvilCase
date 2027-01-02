namespace EvilBrains.EvilCase.Ai;

public enum AiProviderFailure
{
    /// <summary>
    /// The key is invalid or lacks the permission.
    /// </summary>
    KeyRejected = 0,

    /// <summary>
    /// The provider does not answer, is overloaded or limits the requests; the same call may pass later.
    /// </summary>
    Unavailable = 1,

    /// <summary>
    /// The provider refused the request itself.
    /// </summary>
    RequestRejected = 2,

    /// <summary>
    /// The account spent its limit or its credit; no call passes until that changes at the provider.
    /// </summary>
    SpendLimitReached = 3,

    /// <summary>
    /// The provider does not have what the request names, which is the model.
    /// </summary>
    ModelNotFound = 4,
}
