using System.ComponentModel;
using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using ModelContextProtocol.Server;

namespace EvilBrains.EvilCase.Api.Mcp;

[McpServerToolType]
internal static class FileTools
{
    [McpServerTool(Name = "list_act_files", ReadOnly = true, OpenWorld = false)]
    [Description("Lists the files of an act in upload order, each with its current version, whether it is the main file and the signature file that signs it.")]
    public static async Task<FileListResponse> ListActFiles(IFileReader files, [Description("The act.")] Guid actId, CancellationToken token)
    {
        return await files.ListActFiles(actId, token) ?? throw McpProblem.Of(ActProblems.NotFound);
    }

    [McpServerTool(Name = "list_file_versions", ReadOnly = true, OpenWorld = false)]
    [Description("Lists the versions of a file, newest first, with size, upload time and uploader.")]
    public static async Task<FileVersionListResponse> ListFileVersions(IFileReader files, [Description("The file.")] Guid fileId, CancellationToken token)
    {
        return await files.ListFileVersions(fileId, token) ?? throw McpProblem.Of(FileProblems.NotFound);
    }

    [McpServerTool(Name = "read_file_text", ReadOnly = true, OpenWorld = false)]
    [Description(
        "Reads the stored text of a file version: the content of a text format (txt, csv, md, json, xml, html, yaml, log) as it is, "
            + "a DOCX and a workbook (XLSX, XLS) as Markdown, the envelope of a data message (ZFO) and of an e-mail with its body, and "
            + "the list of files of an archive. The files inside those have texts of their own: name the part from list_file_texts. The text comes in pages of 50,000 characters with the page count and the "
            + "total length; read the next page until the last. A text that is not made yet, is missing or cannot be read is an error "
            + "that says why. textVersion tells where the text comes from.")]
    public static async Task<FileTextPage> ReadFileText(
        IFileTextReader reader,
        [Description("The file.")] Guid fileId,
        [Description("The version; the current one where omitted.")] int? version,
        [Description("The page, from 1.")] int page = 1,
        [Description("The part inside the file, as list_file_texts names it; the file itself where omitted.")] string? part = null,
        CancellationToken token = default)
    {
        var result = await reader.ReadFileText(fileId, version, part ?? "", textVersion: null, page, token);

        return result switch
        {
            FileTextPage { Text: null } missing => throw McpProblem.Of(FileTextProblem.Of(missing.State, missing.Reason)),
            FileTextPage read => read,
            FileTextFailure failure => throw McpProblem.Of(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    [McpServerTool(Name = "list_file_texts", ReadOnly = true, OpenWorld = false)]
    [Description(
        "Lists the text of a file version and of every file inside it: the attachments of a data message or an e-mail, the files of "
            + "an archive and the file a signature carries, up to three levels deep. Each item carries its part (pass it to "
            + "read_file_text and create_file_download_link as it is), name, size, PDF page count and the state of its text; "
            + "isTextMissing marks a text that is missing. Where isUnpacked is false, more parts may come; list again later.")]
    public static async Task<FileTextListResponse> ListFileTexts(
        IFileTextReader reader,
        [Description("The file.")] Guid fileId,
        [Description("The version; the current one where omitted.")] int? version = null,
        CancellationToken token = default)
    {
        return await reader.ListFileTexts(fileId, version, token) ?? throw McpProblem.Of(version is null ? FileProblems.NotFound : FileProblems.VersionNotFound);
    }

    [McpServerTool(Name = "rename_file", Destructive = false, OpenWorld = false)]
    [Description(
        "Renames a file. Only the last path segment of fileName is kept; it must not be empty, must not exceed 256 "
            + "characters and must be unique among the files of the file's act.")]
    public static async Task<string> RenameFile(
        IFileWriter writer, [Description("The file.")] Guid fileId, [Description("The new name.")] FileRenameRequest request, CancellationToken token)
    {
        McpProblem.Validate(request);

        var outcome = await writer.RenameFile(fileId, ValidFileName(request.FileName), token);

        return McpProblem.Answer(OutcomeProblems.Of(outcome), "The file was renamed.");
    }

    [McpServerTool(Name = "set_main_file", Destructive = false, OpenWorld = false)]
    [Description("Makes a file the main file of its act; the act's previous main file stops being main.")]
    public static async Task<string> SetMainFile(IFileWriter writer, [Description("The file.")] Guid fileId, CancellationToken token)
    {
        return McpProblem.Answer(OutcomeProblems.Of(await writer.SetMainFile(fileId, token)), "The file is the main file.");
    }

    [McpServerTool(Name = "unset_main_file", Destructive = false, OpenWorld = false)]
    [Description("Leaves the act of a main file without a main file; a file that is not main stays as it is.")]
    public static async Task<string> UnsetMainFile(IFileWriter writer, [Description("The file.")] Guid fileId, CancellationToken token)
    {
        return McpProblem.Answer(OutcomeProblems.Of(await writer.UnsetMainFile(fileId, token)), "The file is not the main file.");
    }

    [McpServerTool(Name = "delete_file", Destructive = true, OpenWorld = false)]
    [Description("Deletes a file with every version. Cannot be undone.")]
    public static async Task<string> DeleteFile(IFileWriter writer, [Description("The file.")] Guid fileId, CancellationToken token)
    {
        return McpProblem.Answer(OutcomeProblems.Of(await writer.DeleteFile(fileId, token), FileProblems.NotFound), "The file was deleted.");
    }

    [McpServerTool(Name = "restore_file_version", Destructive = false, OpenWorld = false)]
    [Description(
        "Stores the content of an older version as the file's new current version. Content equal to the current version "
            + "stores nothing. Returns the file with its current version.")]
    public static async Task<FileListItem> RestoreFileVersion(
        IFileWriter writer, [Description("The file.")] Guid fileId, [Description("The version number to restore.")] int number, CancellationToken token)
    {
        var result = await writer.RestoreFileVersion(fileId, number, token);

        return result switch
        {
            UploadedFile uploaded => uploaded.File,
            FileVersionUploadFailure failure => throw McpProblem.Of(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }

    [McpServerTool(Name = "delete_file_version", Destructive = true, OpenWorld = false)]
    [Description("Deletes one version of a file. The only version is deleted only with the file (delete_file). Cannot be undone.")]
    public static async Task<string> DeleteFileVersion(
        IFileWriter writer, [Description("The file.")] Guid fileId, [Description("The version number.")] int number, CancellationToken token)
    {
        return McpProblem.Answer(OutcomeProblems.Of(await writer.DeleteFileVersion(fileId, number, token)), "The version was deleted.");
    }

    /// <summary>
    /// The name an upload or a rename stores; a tool error where it breaks the rules.
    /// </summary>
    public static string ValidFileName(string fileName)
    {
        var (storedName, problem) = FileNameProblem.Check(fileName);

        return problem is null ? storedName : throw McpProblem.Of(problem);
    }
}
