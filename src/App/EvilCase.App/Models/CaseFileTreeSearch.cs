using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.App.Search;

namespace EvilBrains.EvilCase.App.Models;

/// <summary>
/// What a search term leaves of a case file tree: the cases, acts and files whose names match, what holds them, and
/// everything below a case or act that matches. A shown case or act with something below it is open.
/// </summary>
internal sealed class CaseFileTreeSearch
{
    private readonly HashSet<Guid> shown = [];

    private readonly HashSet<Guid> open = [];

    private CaseFileTreeSearch(CaseFileTree tree, string term)
    {
        this.Any = this.Visit(tree, term, below: false, matchTitle: false);
    }

    /// <summary>
    /// Whether anything matches.
    /// </summary>
    public bool Any { get; }

    /// <summary>
    /// The files left shown.
    /// </summary>
    public int FileCount { get; private set; }

    /// <summary>
    /// The nodes the search opens, case and act ids.
    /// </summary>
    public IReadOnlySet<Guid> Open => this.open;

    public static CaseFileTreeSearch? For(CaseFileTree tree, string term)
    {
        return string.IsNullOrWhiteSpace(term) ? null : new CaseFileTreeSearch(tree, term);
    }

    /// <summary>
    /// A case, act or file id.
    /// </summary>
    public bool Shows(Guid entityId)
    {
        return this.shown.Contains(entityId);
    }

    // The tree's own case has no row, so its title is not searched.
    private bool Visit(CaseFileTree node, string term, bool below, bool matchTitle = true)
    {
        var all = below || (matchTitle && SearchText.Matches(node.Case.Title, term));
        var any = all;

        foreach (var subCase in node.SubCases)
            any |= this.Visit(subCase, term, all);

        foreach (var act in node.Acts)
            any |= this.Visit(act, term, all);

        if (any)
        {
            this.shown.Add(node.Case.CaseId);

            if (node.SubCases.Count > 0 || node.Acts.Count > 0)
                this.open.Add(node.Case.CaseId);
        }

        return any;
    }

    private bool Visit(ActFileTree node, string term, bool below)
    {
        var all = below || SearchText.Matches(node.Act.Title, term);
        var any = all;

        foreach (var file in node.Files)
        {
            if (all || SearchText.Matches(file.FileName, term))
            {
                this.shown.Add(file.FileId);
                this.FileCount++;
                any = true;
            }
        }

        if (any)
        {
            this.shown.Add(node.Act.ActId);

            if (node.Files.Count > 0)
                this.open.Add(node.Act.ActId);
        }

        return any;
    }
}
