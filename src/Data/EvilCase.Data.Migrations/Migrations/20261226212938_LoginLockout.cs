using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

/// <summary>
/// The lockout moves off the account onto the pairs of an e-mail and a client. The two dropped columns of "Users" stay
/// in the mirror, empty from now on.
/// </summary>
public partial class LoginLockout : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        RecordUsers(migrationBuilder, withLockout: false);

        migrationBuilder.Sql("""ALTER TABLE history."Users" ALTER COLUMN "FailedLoginAttempts" DROP NOT NULL;""");

        migrationBuilder.DropColumn(
            name: "FailedLoginAttempts",
            table: "Users");

        migrationBuilder.DropColumn(
            name: "LockoutEnd",
            table: "Users");

        CreateKnownDevices(migrationBuilder);
        CreateLoginFailures(migrationBuilder);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "KnownDevices");
        migrationBuilder.DropTable(name: "LoginFailures");

        migrationBuilder.AddColumn<int>(
            name: "FailedLoginAttempts",
            table: "Users",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "LockoutEnd",
            table: "Users",
            type: "timestamp with time zone",
            nullable: true);

        RecordUsers(migrationBuilder, withLockout: true);
    }

    // The columns are named: the mirror keeps the dropped ones, so the row no longer matches it by position.
    private static void RecordUsers(MigrationBuilder migrationBuilder, bool withLockout)
    {
        var columns = withLockout ? @", ""FailedLoginAttempts"", ""LockoutEnd""" : "";
        var oldValues = withLockout ? @", OLD.""FailedLoginAttempts"", OLD.""LockoutEnd""" : "";
        var newValues = withLockout ? @", NEW.""FailedLoginAttempts"", NEW.""LockoutEnd""" : "";

        migrationBuilder.Sql(
            $"""
            CREATE OR REPLACE FUNCTION history."record_Users"()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $$
            BEGIN
                IF TG_OP = 'DELETE' THEN
                    INSERT INTO history."Users" ("HistoryId", "Operation", "OperationAt", "OperationUserId", "Id", "TenantId", "Email", "PasswordHash", "Role", "Created", "Updated"{columns})
                    VALUES (uuidv7(), TG_OP, clock_timestamp(), history.operation_user_id(), OLD."Id", OLD."TenantId", OLD."Email", OLD."PasswordHash", OLD."Role", OLD."Created", OLD."Updated"{oldValues});
                ELSE
                    INSERT INTO history."Users" ("HistoryId", "Operation", "OperationAt", "OperationUserId", "Id", "TenantId", "Email", "PasswordHash", "Role", "Created", "Updated"{columns})
                    VALUES (uuidv7(), TG_OP, clock_timestamp(), history.operation_user_id(), NEW."Id", NEW."TenantId", NEW."Email", NEW."PasswordHash", NEW."Role", NEW."Created", NEW."Updated"{newValues});
                END IF;

                RETURN NULL;
            END;
            $$;
            """);
    }

    // Outside the history like RefreshTokens: the rows carry the token hash.
    private static void CreateKnownDevices(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "KnownDevices",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Updated = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Expires = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_KnownDevices", static x => x.Id);
                table.ForeignKey(
                    name: "FK_KnownDevices_Users_UserId",
                    column: static x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_KnownDevices_TokenHash",
            table: "KnownDevices",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_KnownDevices_UserId",
            table: "KnownDevices",
            column: "UserId");

        migrationBuilder.Sql(
            """CREATE TRIGGER stamp_timestamps BEFORE INSERT OR UPDATE ON "KnownDevices" FOR EACH ROW EXECUTE FUNCTION stamp_timestamps();""");
    }

    private static void CreateLoginFailures(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LoginFailures",
            columns: static table => new
            {
                EmailHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Client = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                FailedAttempts = table.Column<int>(type: "integer", nullable: false),
                LockoutEnd = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                LastFailure = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
            },
            constraints: static table => table.PrimaryKey("PK_LoginFailures", static x => new { x.EmailHash, x.Client }));

        migrationBuilder.CreateIndex(
            name: "IX_LoginFailures_LastFailure",
            table: "LoginFailures",
            column: "LastFailure");
    }
}
