namespace EvilBrains.EvilCase.Business.Secrets;

/// <summary>
/// Encrypts a secret for the database with the key of the deployment.
/// </summary>
public interface ISecretCipher
{
    /// <summary>
    /// The owner names what the secret belongs to; the result opens only for the same owner.
    /// </summary>
    public byte[] Encrypt(string secret, string owner);

    /// <summary>
    /// Null when the bytes were encrypted with another key or for another owner, or are damaged.
    /// </summary>
    public string? Decrypt(byte[] encrypted, string owner);
}
