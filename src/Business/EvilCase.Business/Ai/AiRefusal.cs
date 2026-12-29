namespace EvilBrains.EvilCase.Business.Ai;

/// <summary>
/// Why no model was called.
/// </summary>
public enum AiRefusal
{
    Disabled = 0,

    CapReached = 1,

    /// <summary>
    /// None is stored, or the deployment's encryption key changed since.
    /// </summary>
    KeyMissing = 2,

    /// <summary>
    /// The chosen model is no longer in the price list.
    /// </summary>
    ModelNotOffered = 3,
}
