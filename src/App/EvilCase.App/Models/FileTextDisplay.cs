using System.Diagnostics;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Icons;
using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.App.Models;

internal static class FileTextDisplay
{
    /// <summary>
    /// Where a wording of the text comes from: "Přepsáno modelem · Claude Opus 5.6 · 29. 12. 2026 10:14".
    /// </summary>
    public static string Source(FileTextVersionItem version)
    {
        return version.Source switch
        {
            FileTextSource.File => "Text ze souboru",
            FileTextSource.Manual => $"Upraveno ručně · {version.AuthorEmail} · {MomentDisplay.Text(version.Created)}",
            FileTextSource.Api => $"Dodáno přes API · {version.AuthorEmail} · {MomentDisplay.Text(version.Created)}",
            FileTextSource.Model => $"Přepsáno modelem · {version.Model} · {MomentDisplay.Text(version.Created)}",
            _ => throw new UnreachableException(),
        };
    }

    public static string SourceIcon(FileTextSource source)
    {
        return source switch
        {
            FileTextSource.File => AppIcons.Check,
            FileTextSource.Manual => AppIcons.Pencil,
            FileTextSource.Api => AppIcons.Key,
            FileTextSource.Model => AppIcons.Sparkles,
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// What the transcript lacks, or null where it is whole.
    /// </summary>
    public static string? Gaps(string text)
    {
        var illegible = FileTextForm.CountIllegible(text);
        var failed = FileTextForm.CountFailedPages(text);

        var places = illegible == 0
            ? null
            : $"V přepisu {Plural.Form(illegible, "je", "jsou", "je")} {Plural.Text(illegible, "nečitelné místo", "nečitelná místa", "nečitelných míst")}.";
        var pages = failed == 0 ? null : $"Nepodařilo se přepsat {Plural.Text(failed, "stranu", "strany", "stran")}.";

        return places is null && pages is null ? null : string.Join(' ', new[] { places, pages }.OfType<string>());
    }

    /// <summary>
    /// What stands in place of a text that is not there.
    /// </summary>
    public static (string Title, string Text) State(FileTextPage page)
    {
        return page.State switch
        {
            FileTextState.Pending => ("Text se připravuje", "Náhled se obnoví sám, okno může zůstat otevřené."),
            FileTextState.Done or FileTextState.NoText => ("Soubor nemá text", "Tento formát text nenese, nebo je dokument prázdný."),
            FileTextState.NotTranscribed => ("Nepřepsáno", Reason(page)),
            FileTextState.Unreadable => ("Text nelze přečíst", Reason(page)),
            _ => throw new UnreachableException(),
        };
    }

    public static string StateIcon(FileTextState state)
    {
        return state switch
        {
            FileTextState.Pending => AppIcons.Clock,
            FileTextState.Done or FileTextState.NoText => AppIcons.FileTypeOther,
            FileTextState.NotTranscribed => AppIcons.FileText,
            FileTextState.Unreadable => AppIcons.AlertTriangle,
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Why there is no text, or why the last run left the one there was; empty where nothing says it.
    /// </summary>
    public static string Reason(FileTextPage page)
    {
        return page.Reason switch
        {
            null => "",
            FileTextReason.WithoutModel => "Soubor byl nahraný bez přepisu modelem.",
            FileTextReason.UploadedEarlier => "Soubor byl nahraný před zavedením přepisu.",
            FileTextReason.Damaged => "Soubor je poškozený nebo chráněný heslem.",
            FileTextReason.TooLarge => "Soubor je příliš velký.",
            FileTextReason.RepeatedFailure => "Opakované pokusy selhaly.",
            FileTextReason.AiDisabled => "AI asistent je vypnutý.",
            FileTextReason.ModelUnavailable => "Model není dostupný. Zkontrolujte nastavení AI asistenta.",
            FileTextReason.LongPdf => $"PDF má {Pages(page)}, přepis spusťte ručně.",
            FileTextReason.TooManyPages => $"PDF má {Pages(page)}, tak dlouhé model nepřepisuje.",
            FileTextReason.NotTranscribable => "Model nepřepsal žádnou stranu.",
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Why the text is not being made although it was asked for.
    /// </summary>
    public static string RequestFailure(ApiException exception)
    {
        return ProblemReply.Of(exception).Title switch
        {
            AiProblems.Disabled => "AI asistent je vypnutý. Zapne ho správce v nastavení.",
            FileProblems.TranscriptionRunning => "Soubor se právě přepisuje. Zkuste to, až přepis skončí.",
            FileProblems.TooManyPages => "PDF je na přepis modelem příliš dlouhé.",
            FileProblems.PartNotFound => "Text přílohy zatím není k dispozici. Nejdřív přepište soubor, ve kterém je.",
            FileProblems.NotFound => "Soubor už neexistuje.",
            _ => "Přepis se nepodařilo spustit. Zkuste to za chvíli znovu.",
        };
    }

    private static string Pages(FileTextPage page)
    {
        return Plural.Text(page.PdfPageCount ?? 0, "stranu", "strany", "stran");
    }
}
