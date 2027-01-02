using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class FileTextChecks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .Annotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .Annotation("Npgsql:Enum:AiModelTier", "Fast,Strong")
            .Annotation("Npgsql:Enum:AiProvider", "Anthropic")
            .Annotation("Npgsql:Enum:AiProviderStop", "KeyRejected,SpendLimitReached")
            .Annotation("Npgsql:Enum:AiPurpose", "FileTranscription,TextScreening")
            .Annotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .Annotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .Annotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .Annotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload,TextUpload")
            .Annotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure,AiDisabled,ModelUnavailable,LongPdf,TooManyPages,NotTranscribable")
            .Annotation("Npgsql:Enum:FileTextScreening", "Pending,Clean,Flagged,FlagRemoved,NotScreened")
            .Annotation("Npgsql:Enum:FileTextSource", "File,Manual,Api,Model")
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
            .OldAnnotation("Npgsql:Enum:AiPurpose", "FileTranscription,TextScreening")
            .OldAnnotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .OldAnnotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .OldAnnotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .OldAnnotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload,TextUpload")
            .OldAnnotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure,AiDisabled,ModelUnavailable,LongPdf,TooManyPages,NotTranscribable")
            .OldAnnotation("Npgsql:Enum:FileTextSource", "File,Manual,Api,Model")
            .OldAnnotation("Npgsql:Enum:FileTextState", "Pending,Done,NoText,NotTranscribed,Unreadable")
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");

        AddColumns(migrationBuilder);
        AddQueueColumns(migrationBuilder);
        AddIndexes(migrationBuilder);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        DropColumns(migrationBuilder);

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .Annotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .Annotation("Npgsql:Enum:AiModelTier", "Fast,Strong")
            .Annotation("Npgsql:Enum:AiProvider", "Anthropic")
            .Annotation("Npgsql:Enum:AiProviderStop", "KeyRejected,SpendLimitReached")
            .Annotation("Npgsql:Enum:AiPurpose", "FileTranscription,TextScreening")
            .Annotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .Annotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .Annotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .Annotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload,TextUpload")
            .Annotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure,AiDisabled,ModelUnavailable,LongPdf,TooManyPages,NotTranscribable")
            .Annotation("Npgsql:Enum:FileTextSource", "File,Manual,Api,Model")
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
            .OldAnnotation("Npgsql:Enum:AiPurpose", "FileTranscription,TextScreening")
            .OldAnnotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .OldAnnotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .OldAnnotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .OldAnnotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload,TextUpload")
            .OldAnnotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure,AiDisabled,ModelUnavailable,LongPdf,TooManyPages,NotTranscribable")
            .OldAnnotation("Npgsql:Enum:FileTextScreening", "Pending,Clean,Flagged,FlagRemoved,NotScreened")
            .OldAnnotation("Npgsql:Enum:FileTextSource", "File,Manual,Api,Model")
            .OldAnnotation("Npgsql:Enum:FileTextState", "Pending,Done,NoText,NotTranscribed,Unreadable")
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");
    }

    private static void AddColumns(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CleanPieces",
            table: "FileTextVersions",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "FlagRemoved",
            table: "FileTextVersions",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "FlagRemovedBy",
            table: "FileTextVersions",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "Screened",
            table: "FileTextVersions",
            type: "timestamp with time zone",
            nullable: true);
    }

    private static void AddQueueColumns(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<FileTextScreening>(
            name: "Screening",
            table: "FileTextVersions",
            type: "\"FileTextScreening\"",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ScreeningAttempts",
            table: "FileTextVersions",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "ScreeningDue",
            table: "FileTextVersions",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ScreeningLeasedUntil",
            table: "FileTextVersions",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ScreeningReason",
            table: "FileTextVersions",
            type: "character varying(500)",
            maxLength: 500,
            nullable: true);
    }

    private static void AddIndexes(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_FileTextVersions_FlagRemovedBy",
            table: "FileTextVersions",
            column: "FlagRemovedBy");

        migrationBuilder.CreateIndex(
            name: "IX_FileTextVersions_ScreeningDue",
            table: "FileTextVersions",
            column: "ScreeningDue",
            filter: "\"Screening\" = 'Pending'");

        migrationBuilder.AddForeignKey(
            name: "FK_FileTextVersions_Users_FlagRemovedBy",
            table: "FileTextVersions",
            column: "FlagRemovedBy",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    private static void DropColumns(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_FileTextVersions_Users_FlagRemovedBy",
            table: "FileTextVersions");

        migrationBuilder.DropIndex(
            name: "IX_FileTextVersions_FlagRemovedBy",
            table: "FileTextVersions");

        migrationBuilder.DropIndex(
            name: "IX_FileTextVersions_ScreeningDue",
            table: "FileTextVersions");

        migrationBuilder.DropColumn(
            name: "CleanPieces",
            table: "FileTextVersions");

        migrationBuilder.DropColumn(
            name: "FlagRemoved",
            table: "FileTextVersions");

        migrationBuilder.DropColumn(
            name: "FlagRemovedBy",
            table: "FileTextVersions");

        migrationBuilder.DropColumn(
            name: "Screened",
            table: "FileTextVersions");

        migrationBuilder.DropColumn(
            name: "Screening",
            table: "FileTextVersions");

        migrationBuilder.DropColumn(
            name: "ScreeningAttempts",
            table: "FileTextVersions");

        migrationBuilder.DropColumn(
            name: "ScreeningDue",
            table: "FileTextVersions");

        migrationBuilder.DropColumn(
            name: "ScreeningLeasedUntil",
            table: "FileTextVersions");

        migrationBuilder.DropColumn(
            name: "ScreeningReason",
            table: "FileTextVersions");
    }
}
