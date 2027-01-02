using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class FileTextParts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_FileTexts_NextAttempt",
            table: "FileTexts");

        migrationBuilder.AddColumn<bool>(
            name: "IsContainer",
            table: "FileTexts",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<int>(
            name: "LeftOutParts",
            table: "FileTexts",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "PartName",
            table: "FileTexts",
            type: "character varying(1024)",
            maxLength: 1024,
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "PartSizeBytes",
            table: "FileTexts",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Part",
            table: "FileLinks",
            type: "character varying(1024)",
            maxLength: 1024,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_FileTexts_IsContainer_NextAttempt",
            table: "FileTexts",
            columns: ["IsContainer", "NextAttempt"],
            filter: "\"State\" = 'Pending'",
            descending: [true, false]);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_FileTexts_IsContainer_NextAttempt",
            table: "FileTexts");

        migrationBuilder.DropColumn(
            name: "IsContainer",
            table: "FileTexts");

        migrationBuilder.DropColumn(
            name: "LeftOutParts",
            table: "FileTexts");

        migrationBuilder.DropColumn(
            name: "PartName",
            table: "FileTexts");

        migrationBuilder.DropColumn(
            name: "PartSizeBytes",
            table: "FileTexts");

        migrationBuilder.DropColumn(
            name: "Part",
            table: "FileLinks");

        migrationBuilder.CreateIndex(
            name: "IX_FileTexts_NextAttempt",
            table: "FileTexts",
            column: "NextAttempt",
            filter: "\"State\" = 'Pending'");
    }
}
