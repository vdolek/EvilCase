using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class NativeEnums : Migration
{
    // Table, column, enum type and the varchar length the column had before.
    private static readonly (string Table, string Column, string Type, int Length)[] EnumColumns =
    [
        ("Acts", "Direction", "ActDirection", 8),
        ("Acts", "Status", "ActStatus", 10),
        ("ApiTokens", "Scope", "ApiTokenScope", 9),
        ("Cases", "Status", "CaseStatus", 18),
        ("Contacts", "Kind", "ContactKind", 9),
        ("FileLinks", "Kind", "FileLinkKind", 13),
        ("Labels", "Color", "LabelColor", 6),
        ("Users", "Role", "UserRole", 5),
    ];

    private static readonly string[] HistorizedTables = ["Acts", "Cases", "Contacts", "Labels", "Users"];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .Annotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .Annotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .Annotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .Annotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .Annotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload")
            .Annotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .Annotation("Npgsql:Enum:UserRole", "User,Admin")
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");

        foreach (var table in EnumTables())
        {
            AlterColumns(migrationBuilder, $"\"{table}\"", table, toEnum: true);

            if (HistorizedTables.Contains(table))
                AlterColumns(migrationBuilder, $"history.\"{table}\"", table, toEnum: true);
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in EnumTables())
        {
            AlterColumns(migrationBuilder, $"\"{table}\"", table, toEnum: false);

            if (HistorizedTables.Contains(table))
                AlterColumns(migrationBuilder, $"history.\"{table}\"", table, toEnum: false);
        }

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .Annotation("Npgsql:PostgresExtension:unaccent", ",,")
            .OldAnnotation("Npgsql:Enum:ActDirection", "Incoming,Outgoing")
            .OldAnnotation("Npgsql:Enum:ActStatus", "InProgress,Sent")
            .OldAnnotation("Npgsql:Enum:ApiTokenScope", "ReadOnly,ReadWrite")
            .OldAnnotation("Npgsql:Enum:CaseStatus", "Active,WaitingOnAuthority,Closed")
            .OldAnnotation("Npgsql:Enum:ContactKind", "Authority,Official,Person")
            .OldAnnotation("Npgsql:Enum:FileLinkKind", "Download,ActUpload,VersionUpload")
            .OldAnnotation("Npgsql:Enum:LabelColor", "Blue,Azure,Indigo,Purple,Pink,Red,Orange,Yellow,Lime,Green,Teal,Cyan,Gray")
            .OldAnnotation("Npgsql:Enum:UserRole", "User,Admin")
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
            .OldAnnotation("Npgsql:PostgresExtension:unaccent", ",,");
    }

    private static IEnumerable<string> EnumTables()
    {
        return EnumColumns.Select(static column => column.Table).Distinct();
    }

    // A varchar becomes an enum only through an explicit cast; an enum becomes a varchar by assignment.
    private static void AlterColumns(MigrationBuilder migrationBuilder, string qualifiedTable, string table, bool toEnum)
    {
        var alterations = EnumColumns
            .Where(column => string.Equals(column.Table, table, StringComparison.Ordinal))
            .Select(column => toEnum
                ? $"ALTER COLUMN \"{column.Column}\" TYPE \"{column.Type}\" USING \"{column.Column}\"::\"{column.Type}\""
                : $"ALTER COLUMN \"{column.Column}\" TYPE character varying({column.Length})");

        migrationBuilder.Sql($"ALTER TABLE {qualifiedTable} {string.Join(", ", alterations)};");
    }
}
