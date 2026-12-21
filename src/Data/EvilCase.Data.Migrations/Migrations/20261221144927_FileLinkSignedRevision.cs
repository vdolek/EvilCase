using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class FileLinkSignedRevision : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""ALTER TYPE "FileLinkKind" ADD VALUE 'SignedRevisionDownload';""");

        migrationBuilder.AddColumn<int>(
            name: "Signature",
            table: "FileLinks",
            type: "integer",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Signature", table: "FileLinks");

        // PostgreSQL drops no enum label: the type is recreated without it, and the links of that kind go with it.
        migrationBuilder.Sql(
            """
            DELETE FROM "FileLinks" WHERE "Kind" = 'SignedRevisionDownload';
            ALTER TYPE "FileLinkKind" RENAME TO "FileLinkKind_old";
            CREATE TYPE "FileLinkKind" AS ENUM ('Download', 'ActUpload', 'VersionUpload');
            ALTER TABLE "FileLinks" ALTER COLUMN "Kind" TYPE "FileLinkKind" USING "Kind"::text::"FileLinkKind";
            DROP TYPE "FileLinkKind_old";
            """);
    }
}
