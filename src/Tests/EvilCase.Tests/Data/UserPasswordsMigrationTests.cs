using EvilBrains.EvilCase.Data;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Migrations.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilCase.Tests.Data;

public class UserPasswordsMigrationTests
{
    [Test]
    public async Task TheMigrationMovesTheCurrentHashAndErasesEveryHashFromTheHistory()
    {
        var name = $"evilcase_migration_{Guid.NewGuid().ToString("N")[..8]}";
        var scratch = await TestDatabase.CreateScratchDatabase(name);

        try
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseNpgsql(scratch, static npgsql => npgsql.UseEvilCaseMigrations())
                .Options;
            await using var context = new ApplicationDbContext(options, new DesignTimeUserContext());

            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("AiUsage");

            var userId = await Seed(context);

            await migrator.MigrateAsync("UserPasswords");

            var hashes = await context.Database
                .SqlQuery<string>($"""SELECT "Hash" AS "Value" FROM "UserPasswords" WHERE "UserId" = {userId}""")
                .ToListAsync();
            var historyColumns = await context.Database
                .SqlQuery<string>(
                    $"""
                    SELECT column_name AS "Value" FROM information_schema.columns
                    WHERE table_schema = 'history' AND table_name = 'Users' AND column_name = 'PasswordHash'
                    """)
                .ToListAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(hashes, Is.EqualTo(["current"]), "the user keeps the hash that held before the migration");
                Assert.That(historyColumns, Is.Empty, "the history of users must keep no password hash");
            }
        }
        finally
        {
            await TestDatabase.DropScratchDatabase(name);
        }
    }

    private static async Task<Guid> Seed(ApplicationDbContext context)
    {
        var accountId = Guid.CreateVersion7();
        var tenantId = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();

        await context.Database.ExecuteSqlAsync($"""INSERT INTO "Accounts" ("Id", "Name") VALUES ({accountId}, 'migration')""");
        await context.Database.ExecuteSqlAsync($"""INSERT INTO "Tenants" ("Id", "AccountId", "Name") VALUES ({tenantId}, {accountId}, 'migration')""");
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Users" ("Id", "TenantId", "Email", "PasswordHash", "Role")
            VALUES ({userId}, {tenantId}, {userId + "@example.com"}, 'replaced', 'Admin')
            """);
        await context.Database.ExecuteSqlAsync($"""UPDATE "Users" SET "PasswordHash" = 'current' WHERE "Id" = {userId}""");

        return userId;
    }
}
