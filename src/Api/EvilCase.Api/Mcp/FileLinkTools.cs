using System.ComponentModel;
using System.Diagnostics;
using System.Security.Claims;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Files.Links;
using EvilBrains.EvilCase.Domain.Files;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;

namespace EvilBrains.EvilCase.Api.Mcp;

/// <summary>
/// File bytes never travel through MCP: a tool hands out a one-time link, which plain HTTP spends.
/// </summary>
[McpServerToolType]
internal static class FileLinkTools
{
    private const string LocalPath = "<local path>";

    [McpServerTool(Name = "create_file_upload_link", Destructive = false, OpenWorld = false)]
    [Description(
        "Creates a one-time link that uploads a file: a new file onto an act (actId) or a new version of a file (fileId); "
            + "name exactly one of actId and fileId. fileName is the name the upload arrives under (at most 256 characters); a new "
            + "version keeps the extension of its file. Send the raw bytes as an HTTP PUT to the URL, as the curl example does; "
            + "at most 150 MB. The link is valid 10 minutes and spent by its first use. The upload answers with the file; 200 "
            + "where the content equals the current version and nothing was stored. With withoutModel no model transcribes the file "
            + "or a part inside it; supply the text with write_file_text or create_file_text_upload_link, for each part from "
            + "list_file_texts.")]
    public static async Task<FileLink> CreateFileUploadLink(
        IFileLinkWriter writer,
        IHttpContextAccessor httpContextAccessor,
        [Description("The name the file arrives under.")] string fileName,
        [Description("The act a new file goes onto.")] Guid? actId = null,
        [Description("The file a new version goes onto.")] Guid? fileId = null,
        [Description("No model transcribes the file.")] bool withoutModel = false,
        CancellationToken token = default)
    {
        var (kind, targetId) = (actId, fileId) switch
        {
            ({ } id, null) => (FileLinkKind.ActUpload, id),
            (null, { } id) => (FileLinkKind.VersionUpload, id),
            _ => throw McpProblem.Of(ApiProblem.ValidationTitle, "Name exactly one of actId and fileId."),
        };

        var storedName = FileTools.ValidFileName(fileName);

        var (link, expires) = await CreateFileLink(
            writer, httpContextAccessor.HttpContext!, new FileLinkTarget { Kind = kind, TargetId = targetId, WithoutModel = withoutModel }, FileLinkRoute.Path, token);

        var url = $"{link}&{FileLinkRoute.FileNameParameter}={Uri.EscapeDataString(storedName)}";

        return new FileLink
        {
            Method = HttpMethods.Put,
            Url = url,
            Expires = expires,
            Curl = $"curl --fail --upload-file '{LocalPath}' '{url}'",
        };
    }

    [McpServerTool(Name = "create_file_download_link", ReadOnly = true, OpenWorld = false)]
    [Description(
        "Creates a one-time link that downloads the content of a file version with an HTTP GET, as the curl example does. The "
            + "link is valid 10 minutes and spent by its first use. With signature, the signedRevision of a PDF signer from "
            + "list_file_signers or verify_file_signers, it downloads the earlier revision of the PDF that signature covers; the "
            + "download is not found where it covers none. With part, as list_file_texts names it, it downloads a file inside the "
            + "version, such as an attachment of a data message. read_file_text reads the text of a file without a download.")]
    public static async Task<FileLink> CreateFileDownloadLink(
        IFileLinkWriter writer,
        IHttpContextAccessor httpContextAccessor,
        [Description("The file.")] Guid fileId,
        [Description("The version; the current one where omitted.")] int? version = null,
        [Description("The signedRevision of a PDF signer, to download the earlier revision that signature covers.")] int? signature = null,
        [Description("The part inside the file, as list_file_texts names it; not together with signature.")] string? part = null,
        CancellationToken token = default)
    {
        // list_file_texts names the file itself with an empty part.
        if (string.IsNullOrEmpty(part))
            part = null;

        if (signature is not null && part is not null)
            throw McpProblem.Of(ApiProblem.ValidationTitle, "Name at most one of signature and part.");

        var kind = signature is null ? FileLinkKind.Download : FileLinkKind.SignedRevisionDownload;
        var target = new FileLinkTarget { Kind = kind, TargetId = fileId, Version = version, Signature = signature, Part = part };
        var (url, expires) = await CreateFileLink(writer, httpContextAccessor.HttpContext!, target, FileLinkRoute.Path, token);

        return new FileLink
        {
            Method = HttpMethods.Get,
            Url = url,
            Expires = expires,
            Curl = $"curl --fail --output '{LocalPath}' '{url}'",
        };
    }

    [McpServerTool(Name = "create_file_text_upload_link", Destructive = false, OpenWorld = false)]
    [Description(
        "Creates a one-time link that stores the text of the current version of a file, or of a part inside it, for a text too "
            + "long for write_file_text. Send the text as an HTTP PUT of a UTF-8 file to the URL, as the curl example does; at most "
            + "2,000,000 characters. The link is valid 10 minutes, spent by its first use and bound to the version current now. "
            + FileTextTools.FormDescription)]
    public static async Task<FileLink> CreateFileTextUploadLink(
        IFileLinkWriter writer,
        IHttpContextAccessor httpContextAccessor,
        [Description("The file.")] Guid fileId,
        [Description("The part inside the file, as list_file_texts names it; the file itself where omitted.")] string? part = null,
        CancellationToken token = default)
    {
        var target = new FileLinkTarget { Kind = FileLinkKind.TextUpload, TargetId = fileId, Part = string.IsNullOrEmpty(part) ? null : part };
        var (url, expires) = await CreateFileLink(writer, httpContextAccessor.HttpContext!, target, FileLinkRoute.TextPath, token);

        return new FileLink
        {
            Method = HttpMethods.Put,
            Url = url,
            Expires = expires,
            Curl = $"curl --fail --upload-file '{LocalPath}' '{url}'",
        };
    }

    /// <summary>
    /// The link is absolute, from the scheme and host the MCP request arrived at; the host filter and the forwarded headers
    /// vouch for both. The token that asks owns the link, so its revocation takes the link along.
    /// </summary>
    private static async Task<(string Url, DateTime Expires)> CreateFileLink(
        IFileLinkWriter writer, HttpContext httpContext, FileLinkTarget target, string path, CancellationToken token)
    {
        var apiTokenId = Guid.Parse(httpContext.User.FindFirstValue(AuthClaims.ApiTokenId)!, CultureInfo.InvariantCulture);

        if (await writer.CreateFileLink(target, apiTokenId, token) is not CreatedFileLink created)
        {
            throw target.Kind switch
            {
                FileLinkKind.ActUpload => McpProblem.Of(ActProblems.NotFound),
                FileLinkKind.VersionUpload => McpProblem.Of(FileProblems.NotFound),
                FileLinkKind.Download or FileLinkKind.TextUpload when target.Part is not null => McpProblem.Of(FileProblems.PartNotFound),
                FileLinkKind.Download or FileLinkKind.SignedRevisionDownload or FileLinkKind.TextUpload => McpProblem.Of(target.Version is null ? FileProblems.NotFound : FileProblems.VersionNotFound),
                _ => throw new UnreachableException(),
            };
        }

        var request = httpContext.Request;
        var url = $"{request.Scheme}://{request.Host}{request.PathBase}{path}?{FileLinkRoute.SecretParameter}={created.Secret}";

        return (url, created.Expires);
    }
}
