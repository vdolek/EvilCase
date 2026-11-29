using EvilBrains.EvilCase.App.Components;

namespace EvilBrains.EvilCase.App.Files;

/// <summary>
/// Carries the files picked on a case to the form of its new act, and the outcome of the form's
/// upload to the detail of the act it created.
/// </summary>
internal interface IActFileHandoff
{
    public void HandPicked(Guid caseId, IReadOnlyList<HeldFile> files);

    /// <summary>
    /// The files handed for the case, once; none for another case.
    /// </summary>
    public IReadOnlyList<HeldFile> TakePicked(Guid caseId);

    public void HandUploaded(FilesCardState files);

    /// <summary>
    /// The files state the form's upload left for the act, once; none for another act.
    /// </summary>
    public FilesCardState? TakeUploaded(Guid actId);
}
