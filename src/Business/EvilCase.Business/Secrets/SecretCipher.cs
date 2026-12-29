using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Business.Secrets;

/// <summary>
/// AES-256-GCM with a random nonce, stored as nonce, tag and ciphertext. The owner is the associated data.
/// </summary>
internal sealed class SecretCipher(IOptions<SecretSettings> settings) : ISecretCipher
{
    private const int NonceSize = 12;

    private const int TagSize = 16;

    private const int HeaderSize = NonceSize + TagSize;

    private readonly byte[] key = SecretSettings.ReadKey(settings.Value.EncryptionKey)
        ?? throw new InvalidOperationException("The encryption key is validated at startup.");

    public byte[] Encrypt(string secret, string owner)
    {
        var plain = Encoding.UTF8.GetBytes(secret);
        var encrypted = new byte[HeaderSize + plain.Length];
        var nonce = encrypted.AsSpan(0, NonceSize);
        var tag = encrypted.AsSpan(NonceSize, TagSize);

        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(this.key, TagSize);

        aes.Encrypt(nonce, plain, encrypted.AsSpan(HeaderSize), tag, Encoding.UTF8.GetBytes(owner));

        return encrypted;
    }

    public string? Decrypt(byte[] encrypted, string owner)
    {
        if (encrypted.Length < HeaderSize)
            return null;

        var plain = new byte[encrypted.Length - HeaderSize];
        var nonce = encrypted.AsSpan(0, NonceSize);
        var tag = encrypted.AsSpan(NonceSize, TagSize);

        using var aes = new AesGcm(this.key, TagSize);

        try
        {
            aes.Decrypt(nonce, encrypted.AsSpan(HeaderSize), tag, plain, Encoding.UTF8.GetBytes(owner));
        }
        catch (AuthenticationTagMismatchException)
        {
            return null;
        }

        return Encoding.UTF8.GetString(plain);
    }
}
