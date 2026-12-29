namespace EvilBrains.EvilCase.Business.Ai;

internal static class AiKeyOwner
{
    /// <summary>
    /// The owner the tenant's key is encrypted for. A changed text closes every stored key.
    /// </summary>
    public static string Of(Guid tenantId)
    {
        return $"ai-key:{tenantId}";
    }
}
