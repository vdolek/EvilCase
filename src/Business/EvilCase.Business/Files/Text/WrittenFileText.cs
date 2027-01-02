using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The current wording after a write; not new where the text was the same already.
/// </summary>
public sealed record WrittenFileText(int FileVersion, FileTextVersionItem Version, bool IsNew);
