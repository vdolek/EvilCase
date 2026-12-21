using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilCase.Data.Migrations.Migrations;

public partial class DropCasesWithFiles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP FUNCTION cases_with_files(uuid[]);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE FUNCTION cases_with_files(case_ids uuid[])
            RETURNS TABLE (case_id uuid)
            LANGUAGE sql
            STABLE
            AS $$
                WITH RECURSIVE tree (root_id, "Id", "TenantId") AS (
                    SELECT c."Id", c."Id", c."TenantId"
                    FROM "Cases" c
                    WHERE c."Id" = ANY (case_ids)
                    UNION
                    SELECT t.root_id, c."Id", c."TenantId"
                    FROM tree t
                    JOIN "Cases" c ON c."ParentCaseId" = t."Id" AND c."TenantId" = t."TenantId"
                )
                SELECT DISTINCT t.root_id
                FROM tree t
                WHERE EXISTS (
                    SELECT 1
                    FROM "Acts" a
                    JOIN "FileAssets" f ON f."ActId" = a."Id"
                    WHERE a."CaseId" = t."Id");
            $$;
            """);
    }
}
