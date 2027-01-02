using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Acts;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.Api.Contract.Comments;
using EvilBrains.EvilCase.Api.Contract.Contacts;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.Business.Acts;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Business.Cases;
using EvilBrains.EvilCase.Business.Comments;
using EvilBrains.EvilCase.Business.Contacts;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Business.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Business.Labels;
using Microsoft.AspNetCore.Http;

namespace EvilBrains.EvilCase.Api.Problems;

/// <summary>
/// The problem each business outcome answers with; null is success.
/// </summary>
internal static class OutcomeProblems
{
    private static readonly ApiProblem UnknownContact = ApiProblem.Conflict(ContactProblems.UnknownContact, ContactProblems.UnknownContactDetail);

    private static readonly ApiProblem AiKeyRejected = new(StatusCodes.Status422UnprocessableEntity, AiProblems.KeyRejected, AiProblems.KeyRejectedDetail);

    private static readonly ApiProblem AiProviderUnavailable = new(
        StatusCodes.Status502BadGateway, AiProblems.ProviderUnavailable, AiProblems.ProviderUnavailableDetail);

    private static readonly ApiProblem UnknownLabel = ApiProblem.Conflict(LabelProblems.UnknownLabel, LabelProblems.UnknownLabelDetail);

    public static ApiProblem? Of(DeleteOutcome outcome, string notFound)
    {
        return outcome switch
        {
            DeleteOutcome.Deleted => null,
            DeleteOutcome.NotFound => ApiProblem.NotFound(notFound),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem Of(CaseCreateFailure failure)
    {
        return failure switch
        {
            CaseCreateFailure.InvalidParent => ApiProblem.Conflict(CaseProblems.InvalidParent, CaseProblems.ParentNotFoundDetail),
            CaseCreateFailure.ContactNotFound => UnknownContact,
            CaseCreateFailure.LabelNotFound => UnknownLabel,
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(CaseUpdateOutcome outcome)
    {
        return outcome switch
        {
            CaseUpdateOutcome.Updated => null,
            CaseUpdateOutcome.NotFound => ApiProblem.NotFound(CaseProblems.NotFound),
            CaseUpdateOutcome.CaseNumberTaken => ApiProblem.Conflict(CaseProblems.NumberTaken, CaseProblems.NumberTakenDetail),
            CaseUpdateOutcome.InvalidCaseNumber => ApiProblem.Invalid(nameof(CaseEditRequest.CaseNumber), CaseProblems.InvalidNumberDetail),
            CaseUpdateOutcome.InvalidParent => ApiProblem.Conflict(CaseProblems.InvalidParent, CaseProblems.InvalidParentDetail),
            CaseUpdateOutcome.ContactNotFound => UnknownContact,
            CaseUpdateOutcome.LabelNotFound => UnknownLabel,
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(LabelAssignmentOutcome outcome, string ownerNotFound)
    {
        return outcome switch
        {
            LabelAssignmentOutcome.Assigned => null,
            LabelAssignmentOutcome.OwnerNotFound => ApiProblem.NotFound(ownerNotFound),
            LabelAssignmentOutcome.LabelNotFound => UnknownLabel,
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem Of(ActCreateFailure failure)
    {
        return failure switch
        {
            ActCreateFailure.CaseNotFound => ApiProblem.Conflict(CaseProblems.UnknownCase, CaseProblems.UnknownCaseDetail),
            ActCreateFailure.ContactNotFound => UnknownContact,
            ActCreateFailure.LabelNotFound => UnknownLabel,
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(ActUpdateOutcome outcome)
    {
        return outcome switch
        {
            ActUpdateOutcome.Updated => null,
            ActUpdateOutcome.NotFound => ApiProblem.NotFound(ActProblems.NotFound),
            ActUpdateOutcome.ContactNotFound => UnknownContact,
            ActUpdateOutcome.ActNumberTaken => ApiProblem.Conflict(ActProblems.NumberTaken, ActProblems.NumberTakenDetail),
            ActUpdateOutcome.InvalidActNumber => ApiProblem.Invalid(nameof(ActEditRequest.ActNumber), ActProblems.InvalidNumberDetail),
            ActUpdateOutcome.LabelNotFound => UnknownLabel,
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(ActStatusOutcome outcome)
    {
        return outcome switch
        {
            ActStatusOutcome.Updated => null,
            ActStatusOutcome.NotFound => ApiProblem.NotFound(ActProblems.NotFound),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem Of(LabelCreateFailure failure)
    {
        return failure switch
        {
            LabelCreateFailure.NameTaken => ApiProblem.Conflict(LabelProblems.NameTaken, LabelProblems.NameTakenDetail),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(LabelUpdateOutcome outcome)
    {
        return outcome switch
        {
            LabelUpdateOutcome.Updated => null,
            LabelUpdateOutcome.NotFound => ApiProblem.NotFound(LabelProblems.NotFound),
            LabelUpdateOutcome.NameTaken => ApiProblem.Conflict(LabelProblems.NameTaken, LabelProblems.NameTakenDetail),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(ContactUpdateOutcome outcome)
    {
        return outcome switch
        {
            ContactUpdateOutcome.Updated => null,
            ContactUpdateOutcome.NotFound => ApiProblem.NotFound(ContactProblems.NotFound),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(ContactDeleteOutcome outcome)
    {
        return outcome switch
        {
            ContactDeleteOutcome.Deleted => null,
            ContactDeleteOutcome.NotFound => ApiProblem.NotFound(ContactProblems.NotFound),
            ContactDeleteOutcome.Referenced => ApiProblem.Conflict(ContactProblems.InUse, ContactProblems.InUseDetail),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// notFound names the case or act a new comment goes onto, otherwise the comment.
    /// </summary>
    public static ApiProblem? Of(CommentWriteOutcome outcome, string notFound = CommentProblems.NotFound)
    {
        return outcome switch
        {
            CommentWriteOutcome.Written => null,
            CommentWriteOutcome.NotFound => ApiProblem.NotFound(notFound),
            CommentWriteOutcome.NotAuthor => new ApiProblem(StatusCodes.Status403Forbidden, CommentProblems.NotAuthor, CommentProblems.NotAuthorDetail),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem Of(UploadFileFailure failure)
    {
        return failure switch
        {
            UploadFileFailure.ActNotFound => ApiProblem.NotFound(ActProblems.NotFound),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(FileRenameOutcome outcome)
    {
        return outcome switch
        {
            FileRenameOutcome.Renamed => null,
            FileRenameOutcome.NotFound => ApiProblem.NotFound(FileProblems.NotFound),
            FileRenameOutcome.NameTaken => ApiProblem.Conflict(FileProblems.NameTaken, FileProblems.NameTakenDetail),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(MainFileOutcome outcome)
    {
        return outcome switch
        {
            MainFileOutcome.Changed => null,
            MainFileOutcome.NotFound => ApiProblem.NotFound(FileProblems.NotFound),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(FileVersionDeleteOutcome outcome)
    {
        return outcome switch
        {
            FileVersionDeleteOutcome.Deleted => null,
            FileVersionDeleteOutcome.NotFound => ApiProblem.NotFound(FileProblems.VersionNotFound),
            FileVersionDeleteOutcome.LastVersion => ApiProblem.Conflict(FileProblems.LastVersion, FileProblems.LastVersionDetail),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem Of(FileVersionUploadFailure failure)
    {
        return failure switch
        {
            FileVersionUploadFailure.FileNotFound => ApiProblem.NotFound(FileProblems.NotFound),
            FileVersionUploadFailure.ExtensionMismatch => ApiProblem.Invalid("fileName", FileProblems.ExtensionMismatchDetail),
            FileVersionUploadFailure.VersionNotFound => ApiProblem.NotFound(FileProblems.VersionNotFound),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem Of(FileTextFailure failure)
    {
        return failure switch
        {
            FileTextFailure.FileNotFound => ApiProblem.NotFound(FileProblems.NotFound),
            FileTextFailure.TextVersionNotFound => ApiProblem.NotFound(FileProblems.TextVersionNotFound),
            FileTextFailure.PageNotFound => ApiProblem.NotFound(FileProblems.TextPageNotFound),
            FileTextFailure.PartNotFound => ApiProblem.NotFound(FileProblems.PartNotFound),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(FileTextRequestOutcome outcome)
    {
        return outcome switch
        {
            FileTextRequestOutcome.Queued => null,
            FileTextRequestOutcome.FileNotFound => ApiProblem.NotFound(FileProblems.NotFound),
            FileTextRequestOutcome.PartNotFound => ApiProblem.NotFound(FileProblems.PartNotFound),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(AiSettingsUpdateOutcome outcome)
    {
        return outcome switch
        {
            AiSettingsUpdateOutcome.Updated => null,
            AiSettingsUpdateOutcome.KeyMissing => ApiProblem.Conflict(AiProblems.KeyMissing, AiProblems.KeyMissingDetail),
            AiSettingsUpdateOutcome.CapMissing => ApiProblem.Invalid(nameof(AiSettingsEditRequest.MonthlyCap), AiProblems.CapMissingDetail),
            AiSettingsUpdateOutcome.UnknownFastModel => ApiProblem.Invalid(nameof(AiSettingsEditRequest.FastModel), AiProblems.UnknownModelDetail),
            AiSettingsUpdateOutcome.UnknownStrongModel => ApiProblem.Invalid(nameof(AiSettingsEditRequest.StrongModel), AiProblems.UnknownModelDetail),
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem? Of(AiKeySaveOutcome outcome)
    {
        return outcome switch
        {
            AiKeySaveOutcome.Saved => null,
            AiKeySaveOutcome.Rejected => AiKeyRejected,
            AiKeySaveOutcome.ProviderUnavailable => AiProviderUnavailable,
            _ => throw new UnreachableException(),
        };
    }

    public static ApiProblem Of(AiConnectionTestFailure failure)
    {
        return failure switch
        {
            AiConnectionTestFailure.KeyMissing => ApiProblem.Conflict(AiProblems.KeyMissing, AiProblems.NoKeyToTestDetail),
            AiConnectionTestFailure.KeyRejected => AiKeyRejected,
            AiConnectionTestFailure.ProviderUnavailable => AiProviderUnavailable,
            _ => throw new UnreachableException(),
        };
    }
}
