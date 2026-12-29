namespace EvilBrains.EvilCase.Business.Secrets;

/// <summary>
/// A class, not a record: a record prints its values.
/// </summary>
internal sealed class SecretSettings
{
    public const string Section = "EvilBrains:EvilCase:Secrets";

    public const int KeySizeInBytes = 32;

    /// <summary>
    /// Base64 of the key every secret in the database is encrypted with.
    /// </summary>
    public string? EncryptionKey { get; init; }

    public bool IsValid => ReadKey(this.EncryptionKey) is not null;

    /// <summary>
    /// Null when the text is not the Base64 of exactly 32 bytes.
    /// </summary>
    public static byte[]? ReadKey(string? base64)
    {
        // One byte more, so a longer key fails instead of being cut.
        var buffer = new byte[KeySizeInBytes + 1];

        return Convert.TryFromBase64String(base64 ?? "", buffer, out var length) && length == KeySizeInBytes
            ? buffer[..KeySizeInBytes]
            : null;
    }
}
