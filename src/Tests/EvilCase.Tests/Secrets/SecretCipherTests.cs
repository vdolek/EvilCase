using System.Text;
using EvilBrains.EvilCase.Business.Secrets;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Secrets;

public class SecretCipherTests
{
    private const string Secret = "synthetic-secret-k3Qx";

    private const string Owner = "ai-key:tenant-a";

    private readonly SecretCipher cipher = Create('a');

    [Test]
    public void ASecretOpensForItsOwner()
    {
        var encrypted = this.cipher.Encrypt(Secret, Owner);

        Assert.That(this.cipher.Decrypt(encrypted, Owner), Is.EqualTo(Secret));
    }

    [Test]
    public void TheCiphertextCarriesNothingReadable()
    {
        var encrypted = this.cipher.Encrypt(Secret, Owner);

        Assert.That(Encoding.UTF8.GetString(encrypted), Does.Not.Contain("secret"));
    }

    [Test]
    public void TheSameSecretIsEncryptedDifferentlyEachTime()
    {
        var first = this.cipher.Encrypt(Secret, Owner);
        var second = this.cipher.Encrypt(Secret, Owner);

        Assert.That(second, Is.Not.EqualTo(first), "a repeated nonce breaks AES-GCM");
    }

    [Test]
    public void ASecretStaysClosedForAnotherOwner()
    {
        var encrypted = this.cipher.Encrypt(Secret, Owner);

        Assert.That(this.cipher.Decrypt(encrypted, "ai-key:tenant-b"), Is.Null, "a ciphertext moved to another tenant's row must not open there");
    }

    [Test]
    public void ASecretStaysClosedUnderAnotherKey()
    {
        var encrypted = this.cipher.Encrypt(Secret, Owner);

        Assert.That(Create('b').Decrypt(encrypted, Owner), Is.Null);
    }

    [Test]
    public void ADamagedCiphertextStaysClosed()
    {
        var encrypted = this.cipher.Encrypt(Secret, Owner);
        encrypted[^1] ^= 1;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.cipher.Decrypt(encrypted, Owner), Is.Null);
            Assert.That(this.cipher.Decrypt(encrypted[..10], Owner), Is.Null, "a cut ciphertext is damage, not a crash");
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("not base64")]
    [TestCase("c2hvcnQ=")]
    [TestCase("YWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFhYWFh")]
    public void OnlyTheBase64OfThirtyTwoBytesIsAKey(string? encryptionKey)
    {
        Assert.That(new SecretSettings { EncryptionKey = encryptionKey }.IsValid, Is.False);
    }

    private static SecretCipher Create(char fill)
    {
        var key = Convert.ToBase64String(Encoding.ASCII.GetBytes(new string(fill, SecretSettings.KeySizeInBytes)));

        return new SecretCipher(Options.Create(new SecretSettings { EncryptionKey = key }));
    }
}
