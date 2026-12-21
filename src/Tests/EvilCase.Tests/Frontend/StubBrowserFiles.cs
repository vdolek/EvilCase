using EvilBrains.EvilCase.App.Files;
using Microsoft.AspNetCore.Components;

namespace EvilBrains.EvilCase.Tests.Frontend;

/// <summary>
/// A render test never reaches the browser; this internal interface cannot be substituted with
/// NSubstitute without a DynamicProxyGenAssembly2 visibility grant, so a plain recorder stands in
/// instead.
/// </summary>
internal sealed class StubBrowserFiles : IBrowserFiles
{
    public List<(Guid FileId, int? Version, string FileName)> Downloaded { get; } = [];

    public List<(string FileName, byte[] Content)> DownloadedContents { get; } = [];

    public List<(Guid FileId, int? Version, int Number, string FileName)> DownloadedSignedRevisions { get; } = [];

    public List<(string MediaType, string Url)> Created { get; } = [];

    public List<string> Revoked { get; } = [];

    /// <summary>
    /// The files each next pick of a held input holds.
    /// </summary>
    public Queue<IReadOnlyList<HeldFile>> Picks { get; } = [];

    public List<int> Released { get; } = [];

    /// <summary>
    /// The bytes of the held files by their number; a held file not here is empty.
    /// </summary>
    public Dictionary<int, byte[]> HeldContents { get; } = [];

    /// <summary>
    /// Stands in for the browser raising the change of the input the held files go to.
    /// </summary>
    public Func<IReadOnlyList<int>, Task> LoadingHeld { get; set; } = static _ => Task.CompletedTask;

    public Task DownloadFile(Guid fileId, int? version, string fileName, CancellationToken token)
    {
        this.Downloaded.Add((fileId, version, fileName));

        return Task.CompletedTask;
    }

    public Task DownloadFileSignedRevision(Guid fileId, int? version, int number, string fileName, CancellationToken token)
    {
        this.DownloadedSignedRevisions.Add((fileId, version, number, fileName));

        return Task.CompletedTask;
    }

    public Task DownloadArchive(string archiveUrl, CancellationToken token)
    {
        return Task.CompletedTask;
    }

    public async Task DownloadContent(string fileName, Stream content, CancellationToken token)
    {
        await using var bytes = new MemoryStream();

        await content.CopyToAsync(bytes, token);
        this.DownloadedContents.Add((fileName, bytes.ToArray()));
    }

    public Task<string> CreateBlobUrl(string mediaType, Stream content, CancellationToken token)
    {
        var url = $"blob:test/{this.Created.Count}";
        this.Created.Add((mediaType, url));

        return Task.FromResult(url);
    }

    public Task RevokeBlobUrl(string url)
    {
        this.Revoked.Add(url);

        return Task.CompletedTask;
    }

    public Task PickFile(ElementReference input, CancellationToken token)
    {
        return Task.CompletedTask;
    }

    public Task AttachDropZone(ElementReference card, CancellationToken token)
    {
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<HeldFile>> HoldFiles(ElementReference input, CancellationToken token)
    {
        return Task.FromResult(this.Picks.TryDequeue(out var files) ? files : []);
    }

    public Task<byte[]> ReadHeldFile(int fileId, CancellationToken token)
    {
        return Task.FromResult(this.HeldContents.GetValueOrDefault(fileId, []));
    }

    public Task ReleaseFiles(IReadOnlyList<int> fileIds)
    {
        this.Released.AddRange(fileIds);

        return Task.CompletedTask;
    }

    public async Task LoadHeldFiles(ElementReference input, IReadOnlyList<int> fileIds, CancellationToken token)
    {
        await this.LoadingHeld(fileIds);
    }
}
