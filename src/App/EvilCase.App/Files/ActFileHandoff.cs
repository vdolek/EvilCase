using EvilBrains.EvilCase.App.Components;

namespace EvilBrains.EvilCase.App.Files;

internal sealed class ActFileHandoff : IActFileHandoff
{
    private Guid pickedCaseId;

    private IReadOnlyList<HeldFile> picked = [];

    private FilesCardState? uploaded;

    public void HandPicked(Guid caseId, IReadOnlyList<HeldFile> files)
    {
        this.pickedCaseId = caseId;
        this.picked = files;
    }

    public IReadOnlyList<HeldFile> TakePicked(Guid caseId)
    {
        var files = this.pickedCaseId == caseId ? this.picked : [];

        this.picked = [];

        return files;
    }

    public void HandUploaded(FilesCardState files)
    {
        this.uploaded = files;
    }

    public FilesCardState? TakeUploaded(Guid actId)
    {
        var files = this.uploaded?.ActId == actId ? this.uploaded : null;

        this.uploaded = null;

        return files;
    }
}
