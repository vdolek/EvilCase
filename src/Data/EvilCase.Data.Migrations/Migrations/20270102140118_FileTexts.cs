using EvilBrains.EvilCase.Domain.Files;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class FileTexts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .Annotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .Annotation("Npgsql:Enum:AiProvider", "Anthropic")
            .Annotation("Npgsql:Enum:AiPurpose", "FileTranscription")
            .Annotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .Annotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .Annotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .Annotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload")
            .Annotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure")
            .Annotation("Npgsql:Enum:FileTextSource", "File")
            .Annotation("Npgsql:Enum:FileTextState", "Pending,Done,NoText,NotTranscribed,Unreadable")
            .Annotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .Annotation("Npgsql:Enum:UserRole", "User,Admin")
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
            .OldAnnotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .OldAnnotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .OldAnnotation("Npgsql:Enum:AiProvider", "Anthropic")
            .OldAnnotation("Npgsql:Enum:AiPurpose", "FileTranscription")
            .OldAnnotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .OldAnnotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .OldAnnotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .OldAnnotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload")
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");

        CreateFileTexts(migrationBuilder);
        CreateFileTextVersions(migrationBuilder);
        CreateIndexes(migrationBuilder);

        string[] stampedTables = ["FileTexts", "FileTextVersions"];

        foreach (var table in stampedTables)
        {
            migrationBuilder.Sql(
                $"""CREATE TRIGGER stamp_timestamps BEFORE INSERT OR UPDATE ON "{table}" FOR EACH ROW EXECUTE FUNCTION stamp_timestamps();""");
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "FileTextVersions");

        migrationBuilder.DropTable(name: "FileTexts");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .Annotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .Annotation("Npgsql:Enum:AiProvider", "Anthropic")
            .Annotation("Npgsql:Enum:AiPurpose", "FileTranscription")
            .Annotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .Annotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .Annotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .Annotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload")
            .Annotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .Annotation("Npgsql:Enum:UserRole", "User,Admin")
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
            .OldAnnotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .OldAnnotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .OldAnnotation("Npgsql:Enum:AiProvider", "Anthropic")
            .OldAnnotation("Npgsql:Enum:AiPurpose", "FileTranscription")
            .OldAnnotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .OldAnnotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .OldAnnotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .OldAnnotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload")
            .OldAnnotation("Npgsql:Enum:FileTextReason", "WithoutModel,UploadedEarlier,Damaged,TooLarge,RepeatedFailure")
            .OldAnnotation("Npgsql:Enum:FileTextSource", "File")
            .OldAnnotation("Npgsql:Enum:FileTextState", "Pending,Done,NoText,NotTranscribed,Unreadable")
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");
    }

    private static void CreateFileTexts(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FileTexts",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                FileVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                Part = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                State = table.Column<FileTextState>(type: "\"FileTextState\"", nullable: false),
                Reason = table.Column<FileTextReason>(type: "\"FileTextReason\"", nullable: true),
                PageCount = table.Column<int>(type: "integer", nullable: true),
                Attempts = table.Column<int>(type: "integer", nullable: false),
                NextAttempt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                LeasedUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Updated = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_FileTexts", static x => x.Id);
                table.ForeignKey(
                    name: "FK_FileTexts_FileVersions_FileVersionId",
                    column: static x => x.FileVersionId,
                    principalTable: "FileVersions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_FileTexts_Tenants_TenantId",
                    column: static x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FileTexts_Users_UserId",
                    column: static x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });
    }

    private static void CreateFileTextVersions(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FileTextVersions",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                FileTextId = table.Column<Guid>(type: "uuid", nullable: false),
                Number = table.Column<int>(type: "integer", nullable: false),
                Text = table.Column<string>(type: "text", nullable: false),
                Length = table.Column<int>(type: "integer", nullable: false),
                Source = table.Column<FileTextSource>(type: "\"FileTextSource\"", nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Updated = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_FileTextVersions", static x => x.Id);
                table.ForeignKey(
                    name: "FK_FileTextVersions_FileTexts_FileTextId",
                    column: static x => x.FileTextId,
                    principalTable: "FileTexts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_FileTextVersions_Tenants_TenantId",
                    column: static x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_FileTextVersions_Users_UserId",
                    column: static x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });
    }

    private static void CreateIndexes(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_FileTexts_FileVersionId",
            table: "FileTexts",
            column: "FileVersionId");

        migrationBuilder.CreateIndex(
            name: "IX_FileTexts_NextAttempt",
            table: "FileTexts",
            column: "NextAttempt",
            filter: "\"State\" = 'Pending'");

        migrationBuilder.CreateIndex(
            name: "IX_FileTexts_TenantId_FileVersionId_Part",
            table: "FileTexts",
            columns: ["TenantId", "FileVersionId", "Part"],
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FileTexts_UserId",
            table: "FileTexts",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_FileTextVersions_FileTextId",
            table: "FileTextVersions",
            column: "FileTextId");

        migrationBuilder.CreateIndex(
            name: "IX_FileTextVersions_TenantId_FileTextId_Number",
            table: "FileTextVersions",
            columns: ["TenantId", "FileTextId", "Number"],
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_FileTextVersions_UserId",
            table: "FileTextVersions",
            column: "UserId");
    }
}
