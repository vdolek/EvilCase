using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class AiUsage : Migration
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
            .Annotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .Annotation("Npgsql:Enum:UserRole", "User,Admin")
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
            .OldAnnotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .OldAnnotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .OldAnnotation("Npgsql:Enum:AiProvider", "Anthropic")
            .OldAnnotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .OldAnnotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .OldAnnotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .OldAnnotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload")
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");

        CreateAiUsages(migrationBuilder);

        migrationBuilder.Sql(
            """CREATE TRIGGER stamp_timestamps BEFORE INSERT OR UPDATE ON "AiUsages" FOR EACH ROW EXECUTE FUNCTION stamp_timestamps();""");

        RejectChanges(migrationBuilder);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AiUsages");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .Annotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .Annotation("Npgsql:Enum:AiProvider", "Anthropic")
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
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");
    }

    private static void CreateAiUsages(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AiUsages",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Purpose = table.Column<AiPurpose>(type: "\"AiPurpose\"", nullable: false),
                Provider = table.Column<AiProvider>(type: "\"AiProvider\"", nullable: false),
                Model = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                InputTokens = table.Column<long>(type: "bigint", nullable: false),
                CacheReadTokens = table.Column<long>(type: "bigint", nullable: false),
                CacheWriteTokens = table.Column<long>(type: "bigint", nullable: false),
                OutputTokens = table.Column<long>(type: "bigint", nullable: false),
                Cost = table.Column<decimal>(type: "numeric(20,10)", nullable: false, precision: 20, scale: 10),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Updated = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_AiUsages", static x => x.Id);
                table.ForeignKey(
                    name: "FK_AiUsages_Tenants_TenantId",
                    column: static x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_AiUsages_Users_UserId",
                    column: static x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AiUsages_TenantId_Created",
            table: "AiUsages",
            columns: ["TenantId", "Created"]);

        migrationBuilder.CreateIndex(
            name: "IX_AiUsages_UserId",
            table: "AiUsages",
            column: "UserId");
    }

    private static void RejectChanges(MigrationBuilder migrationBuilder)
    {
        // The function of the history tables, here on a table of its own schema.
        migrationBuilder.Sql(
            """
            CREATE OR REPLACE FUNCTION history.reject_write()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $$
            BEGIN
                RAISE EXCEPTION '%.% is append only', TG_TABLE_SCHEMA, TG_TABLE_NAME;
            END;
            $$;
            """);

        migrationBuilder.Sql(
            """CREATE TRIGGER reject_write BEFORE UPDATE OR DELETE ON "AiUsages" FOR EACH ROW EXECUTE FUNCTION history.reject_write();""");

        migrationBuilder.Sql(
            """CREATE TRIGGER reject_truncate BEFORE TRUNCATE ON "AiUsages" FOR EACH STATEMENT EXECUTE FUNCTION history.reject_write();""");
    }
}
