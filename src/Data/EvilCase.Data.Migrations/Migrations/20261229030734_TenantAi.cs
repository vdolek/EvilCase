using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class TenantAi : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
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
            .OldAnnotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .OldAnnotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .OldAnnotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .OldAnnotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload,SignedRevisionDownload")
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");

        CreateTenantAiSettings(migrationBuilder);
        CreateTenantAiKeys(migrationBuilder);

        StampTimestamps(migrationBuilder, "TenantAiSettings");
        StampTimestamps(migrationBuilder, "TenantAiKeys");
        RecordHistory(migrationBuilder, "TenantAiSettings");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""DROP TRIGGER record_history ON "TenantAiSettings";""");
        migrationBuilder.Sql("""DROP FUNCTION history."record_TenantAiSettings"();""");
        migrationBuilder.Sql("""DROP TABLE history."TenantAiSettings";""");

        migrationBuilder.DropTable(name: "TenantAiKeys");
        migrationBuilder.DropTable(name: "TenantAiSettings");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .Annotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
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
    }

    private static void CreateTenantAiSettings(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TenantAiSettings",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                Provider = table.Column<AiProvider>(type: "\"AiProvider\"", nullable: false),
                MonthlyCap = table.Column<decimal>(type: "numeric(10,2)", nullable: false, precision: 10, scale: 2),
                PeriodStart = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                FastModel = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                StrongModel = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                KeyHint = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                KeySaved = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Updated = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_TenantAiSettings", static x => x.Id);
                table.CheckConstraint("CK_TenantAiSettings_EnabledWithKeyAndCap", "NOT \"IsEnabled\" OR (\"KeyHint\" IS NOT NULL AND \"MonthlyCap\" > 0)");
                table.ForeignKey(
                    name: "FK_TenantAiSettings_Tenants_TenantId",
                    column: static x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TenantAiSettings_TenantId",
            table: "TenantAiSettings",
            column: "TenantId",
            unique: true);
    }

    // Outside the history: a replaced or deleted key must not survive in it, not even encrypted.
    private static void CreateTenantAiKeys(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TenantAiKeys",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                Ciphertext = table.Column<byte[]>(type: "bytea", maxLength: 1024, nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Updated = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_TenantAiKeys", static x => x.Id);
                table.ForeignKey(
                    name: "FK_TenantAiKeys_Tenants_TenantId",
                    column: static x => x.TenantId,
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TenantAiKeys_TenantId",
            table: "TenantAiKeys",
            column: "TenantId",
            unique: true);
    }

    private static void StampTimestamps(MigrationBuilder migrationBuilder, string table)
    {
        migrationBuilder.Sql(
            $"""CREATE TRIGGER stamp_timestamps BEFORE INSERT OR UPDATE ON "{table}" FOR EACH ROW EXECUTE FUNCTION stamp_timestamps();""");
    }

    private static void RecordHistory(MigrationBuilder migrationBuilder, string table)
    {
        migrationBuilder.Sql(
            $"""
            CREATE TABLE history."{table}" (
                "HistoryId" uuid NOT NULL PRIMARY KEY,
                "Operation" character varying(6) NOT NULL,
                "OperationAt" timestamp with time zone NOT NULL,
                "OperationUserId" uuid,
                LIKE public."{table}"
            );
            """);

        migrationBuilder.Sql($"""CREATE INDEX "IX_{table}_Id" ON history."{table}" ("Id");""");

        migrationBuilder.Sql(
            $"""
            CREATE FUNCTION history."record_{table}"()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $$
            BEGIN
                IF TG_OP = 'DELETE' THEN
                    INSERT INTO history."{table}"
                    SELECT uuidv7(), TG_OP, clock_timestamp(), history.operation_user_id(), (OLD).*;
                ELSE
                    INSERT INTO history."{table}"
                    SELECT uuidv7(), TG_OP, clock_timestamp(), history.operation_user_id(), (NEW).*;
                END IF;

                RETURN NULL;
            END;
            $$;
            """);

        migrationBuilder.Sql(
            $"""
            CREATE TRIGGER record_history AFTER INSERT OR UPDATE OR DELETE ON "{table}"
            FOR EACH ROW EXECUTE FUNCTION history."record_{table}"();
            """);

        migrationBuilder.Sql(
            $"""
            CREATE TRIGGER reject_write BEFORE UPDATE OR DELETE ON history."{table}"
            FOR EACH ROW EXECUTE FUNCTION history.reject_write();
            """);

        migrationBuilder.Sql(
            $"""
            CREATE TRIGGER reject_truncate BEFORE TRUNCATE ON history."{table}"
            FOR EACH STATEMENT EXECUTE FUNCTION history.reject_write();
            """);
    }
}
