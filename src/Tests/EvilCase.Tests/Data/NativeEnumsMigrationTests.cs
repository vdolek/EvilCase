using EvilBrains.EvilCase.Data;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Migrations.DbContexts;
using EvilBrains.EvilCase.Domain.Acts;
using EvilBrains.EvilCase.Domain.Cases;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilCase.Tests.Data;

public class NativeEnumsMigrationTests
{
    [Test]
    public async Task TheMigrationKeepsEveryStoredNameAsItsEnumValueInTheTablesAndTheirHistory()
    {
        var name = $"evilcase_migration_{Guid.NewGuid().ToString("N")[..8]}";
        var scratch = await TestDatabase.CreateScratchDatabase(name);

        try
        {
            // The connection string goes into the options: only then does EF map the enums onto its connections.
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(scratch, static npgsql => npgsql.UseEvilCaseMigrations())
                .Options;
            await using var context = new ApplicationDbContext(options, new DesignTimeUserContext());

            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("CaseTree");

            await Seed(context);

            await migrator.MigrateAsync("NativeEnums");

            var caseStatuses = await context.Database
                .SqlQuery<CaseStatus>($"""SELECT "Status" AS "Value" FROM "Cases" UNION ALL SELECT "Status" FROM history."Cases" """)
                .ToListAsync();
            var actDirections = await context.Database
                .SqlQuery<ActDirection>($"""SELECT "Direction" AS "Value" FROM "Acts" UNION ALL SELECT "Direction" FROM history."Acts" """)
                .ToListAsync();
            var actStatuses = await context.Database
                .SqlQuery<ActStatus>($"""SELECT "Status" AS "Value" FROM "Acts" UNION ALL SELECT "Status" FROM history."Acts" """)
                .ToListAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(caseStatuses, Is.EqualTo([CaseStatus.WaitingOnAuthority, CaseStatus.WaitingOnAuthority]), "a case's status keeps its value in the table and in its history");
                Assert.That(actDirections, Is.EqualTo([ActDirection.Outgoing, ActDirection.Outgoing]), "an act's direction keeps its value in the table and in its history");
                Assert.That(actStatuses, Is.EqualTo([ActStatus.Sent, ActStatus.Sent]), "an act's status keeps its value in the table and in its history");
            }
        }
        finally
        {
            await TestDatabase.DropScratchDatabase(name);
        }
    }

    private static async Task Seed(ApplicationDbContext context)
    {
        var accountId = Guid.CreateVersion7();
        var tenantId = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();
        var contactId = Guid.CreateVersion7();
        var caseId = Guid.CreateVersion7();

        await context.Database.ExecuteSqlAsync($"""INSERT INTO "Accounts" ("Id", "Name") VALUES ({accountId}, 'migration')""");
        await context.Database.ExecuteSqlAsync($"""INSERT INTO "Tenants" ("Id", "AccountId", "Name") VALUES ({tenantId}, {accountId}, 'migration')""");
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Users" ("Id", "TenantId", "Email", "PasswordHash", "Role", "FailedLoginAttempts")
            VALUES ({userId}, {tenantId}, {userId + "@example.com"}, 'hash', 'Admin', 0)
            """);
        await context.Database.ExecuteSqlAsync(
            $"""INSERT INTO "Contacts" ("Id", "TenantId", "Kind", "Name") VALUES ({contactId}, {tenantId}, 'Authority', 'Úřad')""");
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Cases" ("Id", "TenantId", "UserId", "CaseNumber", "Date", "Title", "Status")
            VALUES ({caseId}, {tenantId}, {userId}, 'EC/20261217-001', '2026-12-17', 'Spis', 'WaitingOnAuthority')
            """);
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Acts" ("Id", "TenantId", "UserId", "CaseId", "ActNumber", "Date", "Title", "Direction", "ContactId", "Status")
            VALUES ({Guid.CreateVersion7()}, {tenantId}, {userId}, {caseId}, 'EC/20261217-001/20261217-001', '2026-12-17', 'Úkon', 'Outgoing', {contactId}, 'Sent')
            """);
    }
}
