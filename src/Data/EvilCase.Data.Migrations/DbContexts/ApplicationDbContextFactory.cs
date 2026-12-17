using EvilBrains.EvilCase.Data.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EvilBrains.EvilCase.Data.Migrations.DbContexts;

/// <summary>
/// The options name no connection string, so EF maps no enum onto the connections of a context made here.
/// </summary>
public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

        optionsBuilder.UseNpgsql(static npgsql => npgsql.UseEvilCaseMigrations());

        var dbContext = new ApplicationDbContext(optionsBuilder.Options, new DesignTimeUserContext());
        return dbContext;
    }
}
