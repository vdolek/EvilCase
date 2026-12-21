using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class FileSignatureFirstVerification : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "SignatureValid",
            table: "FileVersions",
            type: "boolean",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "SignatureVerified",
            table: "FileVersions",
            type: "timestamp with time zone",
            nullable: true);

        // The record trigger inserts the row by position, so the mirror takes the columns last and in the same order.
        migrationBuilder.Sql("""ALTER TABLE history."FileVersions" ADD COLUMN "SignatureValid" boolean;""");
        migrationBuilder.Sql("""ALTER TABLE history."FileVersions" ADD COLUMN "SignatureVerified" timestamp with time zone;""");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""ALTER TABLE history."FileVersions" DROP COLUMN "SignatureVerified";""");
        migrationBuilder.Sql("""ALTER TABLE history."FileVersions" DROP COLUMN "SignatureValid";""");

        migrationBuilder.DropColumn(name: "SignatureVerified", table: "FileVersions");
        migrationBuilder.DropColumn(name: "SignatureValid", table: "FileVersions");
    }
}
