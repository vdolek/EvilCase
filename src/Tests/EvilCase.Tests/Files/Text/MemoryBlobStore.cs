using System.Security.Cryptography;
using EvilBrains.EvilCase.Files;

namespace EvilBrains.EvilCase.Tests.Files.Text;

/// <summary>
/// Holds the bytes of each blob, so a document that is no text goes through it.
/// </summary>
internal sealed class MemoryBlobStore : IFileBlobStore
{
    public Dictionary<string, byte[]> Blobs { get; } = [with(StringComparer.Ordinal)];

    public bool IsBroken { get; set; }

    public async Task<FileBlobInfo> WriteFileBlob(Guid tenantId, Guid fileVersionId, Stream content, CancellationToken token)
    {
        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, token);

        var bytes = buffer.ToArray();
        var storagePath = $"{tenantId}/{fileVersionId}";
        this.Blobs[storagePath] = bytes;

        return new FileBlobInfo { StoragePath = storagePath, ContentHash = Convert.ToHexStringLower(SHA256.HashData(bytes)), SizeBytes = bytes.Length };
    }

    public Stream? ReadFileBlob(string storagePath)
    {
        if (this.IsBroken)
            throw new IOException("The disk failed.");

        return this.Blobs.TryGetValue(storagePath, out var bytes) ? new MemoryStream(bytes, writable: false) : null;
    }
}
