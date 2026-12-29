using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

/// <summary>
/// The password hash moves off "Users" into a table without history (EC-0045). The hashes the history of "Users"
/// already holds are erased and its column is dropped.
/// </summary>
public partial class UserPasswords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        CreateUserPasswords(migrationBuilder);

        migrationBuilder.Sql(
            """
            INSERT INTO "UserPasswords" ("Id", "UserId", "Hash")
            SELECT uuidv7(), "Id", "PasswordHash" FROM "Users";
            """);

        RecordUsers(migrationBuilder, withPassword: false);

        migrationBuilder.DropColumn(
            name: "PasswordHash",
            table: "Users");

        // The history is append only; the overwrite empties the stored hashes before the column goes.
        migrationBuilder.Sql(
            """
            ALTER TABLE history."Users" DISABLE TRIGGER reject_write;
            ALTER TABLE history."Users" ALTER COLUMN "PasswordHash" DROP NOT NULL;
            UPDATE history."Users" SET "PasswordHash" = NULL;
            ALTER TABLE history."Users" ENABLE TRIGGER reject_write;
            ALTER TABLE history."Users" DROP COLUMN "PasswordHash";
            """);

        // A dropped column and an overwritten row keep their values on disk until the table is rewritten. VACUUM
        // runs outside a transaction.
        migrationBuilder.Sql("""VACUUM FULL history."Users", "Users";""", suppressTransaction: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""ALTER TABLE history."Users" ADD COLUMN "PasswordHash" character varying(256);""");

        migrationBuilder.AddColumn<string>(
            name: "PasswordHash",
            table: "Users",
            type: "character varying(256)",
            maxLength: 256,
            nullable: true);

        migrationBuilder.Sql(
            """
            UPDATE "Users" SET "PasswordHash" = COALESCE(
                (SELECT "Hash" FROM "UserPasswords" WHERE "UserId" = "Users"."Id"), '');
            """);

        migrationBuilder.AlterColumn<string>(
            name: "PasswordHash",
            table: "Users",
            type: "character varying(256)",
            maxLength: 256,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(256)",
            oldMaxLength: 256,
            oldNullable: true);

        RecordUsers(migrationBuilder, withPassword: true);

        migrationBuilder.DropTable(name: "UserPasswords");
    }

    // Outside the history: a replaced hash must not survive in it.
    private static void CreateUserPasswords(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UserPasswords",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Hash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Updated = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_UserPasswords", static x => x.Id);
                table.ForeignKey(
                    name: "FK_UserPasswords_Users_UserId",
                    column: static x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UserPasswords_UserId",
            table: "UserPasswords",
            column: "UserId",
            unique: true);

        migrationBuilder.Sql(
            """CREATE TRIGGER stamp_timestamps BEFORE INSERT OR UPDATE ON "UserPasswords" FOR EACH ROW EXECUTE FUNCTION stamp_timestamps();""");
    }

    private static void RecordUsers(MigrationBuilder migrationBuilder, bool withPassword)
    {
        var column = withPassword ? @", ""PasswordHash""" : "";
        var oldValue = withPassword ? @", OLD.""PasswordHash""" : "";
        var newValue = withPassword ? @", NEW.""PasswordHash""" : "";

        migrationBuilder.Sql(
            $"""
            CREATE OR REPLACE FUNCTION history."record_Users"()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $$
            BEGIN
                IF TG_OP = 'DELETE' THEN
                    INSERT INTO history."Users" ("HistoryId", "Operation", "OperationAt", "OperationUserId", "Id", "TenantId", "Email", "Role", "Created", "Updated"{column})
                    VALUES (uuidv7(), TG_OP, clock_timestamp(), history.operation_user_id(), OLD."Id", OLD."TenantId", OLD."Email", OLD."Role", OLD."Created", OLD."Updated"{oldValue});
                ELSE
                    INSERT INTO history."Users" ("HistoryId", "Operation", "OperationAt", "OperationUserId", "Id", "TenantId", "Email", "Role", "Created", "Updated"{column})
                    VALUES (uuidv7(), TG_OP, clock_timestamp(), history.operation_user_id(), NEW."Id", NEW."TenantId", NEW."Email", NEW."Role", NEW."Created", NEW."Updated"{newValue});
                END IF;

                RETURN NULL;
            END;
            $$;
            """);
    }
}
