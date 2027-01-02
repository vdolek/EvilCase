using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class TranscriptionModelChoice : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .Annotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .Annotation("Npgsql:Enum:AiModelTier", "Fast,Strong")
            .Annotation("Npgsql:Enum:AiProvider", "Anthropic")
            .Annotation("Npgsql:Enum:AiProviderStop", "KeyRejected,SpendLimitReached")
            .Annotation("Npgsql:Enum:AiPurpose", "FileTranscription")
            .Annotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .Annotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .Annotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .Annotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload,TextUpload")
            .Annotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure")
            .Annotation("Npgsql:Enum:FileTextSource", "File,Manual,Api")
            .Annotation("Npgsql:Enum:FileTextState", "Pending,Done,NoText,NotTranscribed,Unreadable")
            .Annotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .Annotation("Npgsql:Enum:UserRole", "User,Admin")
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
            .OldAnnotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .OldAnnotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .OldAnnotation("Npgsql:Enum:AiProvider", "Anthropic")
            .OldAnnotation("Npgsql:Enum:AiProviderStop", "KeyRejected,SpendLimitReached")
            .OldAnnotation("Npgsql:Enum:AiPurpose", "FileTranscription")
            .OldAnnotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .OldAnnotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .OldAnnotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .OldAnnotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload,TextUpload")
            .OldAnnotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure")
            .OldAnnotation("Npgsql:Enum:FileTextSource", "File,Manual,Api")
            .OldAnnotation("Npgsql:Enum:FileTextState", "Pending,Done,NoText,NotTranscribed,Unreadable")
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");

        migrationBuilder.AddColumn<AiModelTier>(
            name: "TranscriptionModel",
            table: "TenantAiSettings",
            type: "\"AiModelTier\"",
            nullable: false,
            defaultValue: AiModelTier.Strong);

        // The history takes a row as it is, so its columns keep the order of the table.
        migrationBuilder.Sql("""ALTER TABLE history."TenantAiSettings" ADD COLUMN "TranscriptionModel" "AiModelTier";""");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""ALTER TABLE history."TenantAiSettings" DROP COLUMN "TranscriptionModel";""");

        migrationBuilder.DropColumn(
            name: "TranscriptionModel",
            table: "TenantAiSettings");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .Annotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .Annotation("Npgsql:Enum:AiProvider", "Anthropic")
            .Annotation("Npgsql:Enum:AiProviderStop", "KeyRejected,SpendLimitReached")
            .Annotation("Npgsql:Enum:AiPurpose", "FileTranscription")
            .Annotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .Annotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .Annotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .Annotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload,TextUpload")
            .Annotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure")
            .Annotation("Npgsql:Enum:FileTextSource", "File,Manual,Api")
            .Annotation("Npgsql:Enum:FileTextState", "Pending,Done,NoText,NotTranscribed,Unreadable")
            .Annotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .Annotation("Npgsql:Enum:UserRole", "User,Admin")
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
            .OldAnnotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .OldAnnotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .OldAnnotation("Npgsql:Enum:AiModelTier", "Fast,Strong")
            .OldAnnotation("Npgsql:Enum:AiProvider", "Anthropic")
            .OldAnnotation("Npgsql:Enum:AiProviderStop", "KeyRejected,SpendLimitReached")
            .OldAnnotation("Npgsql:Enum:AiPurpose", "FileTranscription")
            .OldAnnotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .OldAnnotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .OldAnnotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .OldAnnotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload,TextUpload")
            .OldAnnotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure")
            .OldAnnotation("Npgsql:Enum:FileTextSource", "File,Manual,Api")
            .OldAnnotation("Npgsql:Enum:FileTextState", "Pending,Done,NoText,NotTranscribed,Unreadable")
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");
    }
}
