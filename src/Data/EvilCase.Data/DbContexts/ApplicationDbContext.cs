using System.Linq.Expressions;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EvilBrains.EvilCase.Data.DbContexts;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IUserContext userContext) : DbContext(options)
{
    private readonly IUserContext userContext = userContext;

    public DbSet<Account> Accounts => this.Set<Account>();

    public DbSet<Tenant> Tenants => this.Set<Tenant>();

    public DbSet<User> Users => this.Set<User>();

    public DbSet<UserPassword> UserPasswords => this.Set<UserPassword>();

    public DbSet<RefreshToken> RefreshTokens => this.Set<RefreshToken>();

    public DbSet<ApiToken> ApiTokens => this.Set<ApiToken>();

    public DbSet<KnownDevice> KnownDevices => this.Set<KnownDevice>();

    public DbSet<LoginFailure> LoginFailures => this.Set<LoginFailure>();

    public DbSet<FileLink> FileLinks => this.Set<FileLink>();

    public DbSet<Contact> Contacts => this.Set<Contact>();

    public DbSet<Case> Cases => this.Set<Case>();

    public DbSet<Act> Acts => this.Set<Act>();

    public DbSet<FileAsset> FileAssets => this.Set<FileAsset>();

    public DbSet<FileVersion> FileVersions => this.Set<FileVersion>();

    public DbSet<FileText> FileTexts => this.Set<FileText>();

    public DbSet<FileTextVersion> FileTextVersions => this.Set<FileTextVersion>();

    public DbSet<Comment> Comments => this.Set<Comment>();

    public DbSet<Label> Labels => this.Set<Label>();

    public DbSet<LabelAssignment> LabelAssignments => this.Set<LabelAssignment>();

    public DbSet<TenantAiSettings> TenantAiSettings => this.Set<TenantAiSettings>();

    public DbSet<TenantAiKey> TenantAiKeys => this.Set<TenantAiKey>();

    public DbSet<AiUsage> AiUsages => this.Set<AiUsage>();

    /// <summary>
    /// The cases above the case, as a query root; a projection calls <see cref="DatabaseFunctions.CaseAncestors"/>.
    /// </summary>
    public IQueryable<CaseAncestor> CaseAncestors(Guid caseId)
    {
        return this.FromExpression(() => DatabaseFunctions.CaseAncestors(caseId));
    }

    /// <summary>
    /// The case and every case below it, as a query root; a projection calls <see cref="DatabaseFunctions.CaseTree"/>.
    /// </summary>
    public IQueryable<Case> CaseTree(Guid caseId)
    {
        return this.FromExpression(() => DatabaseFunctions.CaseTree(caseId));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureDbFunctions(modelBuilder);
        ConfigureExtensions(modelBuilder);
        ConfigureEntities(modelBuilder);
        this.ConfigureTenancy(modelBuilder);
        ConfigureAccounts(modelBuilder);
        ConfigureCases(modelBuilder);
        ConfigureActs(modelBuilder);
        ConfigureFiles(modelBuilder);
        ConfigureComments(modelBuilder);
        ConfigureLabels(modelBuilder);
        ConfigureAi(modelBuilder);
        ConfigureEnums(modelBuilder);
    }

    private static void ConfigureDbFunctions(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasDbFunction(typeof(DatabaseFunctions).GetMethod(nameof(DatabaseFunctions.Unaccent), [typeof(string)])!)
            .HasName("immutable_unaccent");

        modelBuilder
            .HasDbFunction(typeof(DatabaseFunctions).GetMethod(nameof(DatabaseFunctions.FileNameKey), [typeof(string)])!)
            .HasName("file_name_key");

        modelBuilder
            .HasDbFunction(typeof(DatabaseFunctions).GetMethod(nameof(DatabaseFunctions.CaseAncestors), [typeof(Guid)])!)
            .HasName("case_ancestors");

        modelBuilder
            .HasDbFunction(typeof(DatabaseFunctions).GetMethod(nameof(DatabaseFunctions.CaseTree), [typeof(Guid)])!)
            .HasName("case_tree");

        // A case stands on a path once, so its id keys the row.
        modelBuilder.Entity<CaseAncestor>()
            .HasKey(static ancestor => ancestor.CaseId);

        // Never queried: EF Core 11 materializes the function's keyed rows only through a mapped view.
        modelBuilder.Entity<CaseAncestor>()
            .ToView("case_ancestors");
    }

    private static void ConfigureExtensions(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("unaccent");
        modelBuilder.HasPostgresExtension("pg_trgm");
    }

    private static void ConfigureEntities(ModelBuilder modelBuilder)
    {
        var entityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(static type => typeof(IEntity).IsAssignableFrom(type.ClrType))
            .ToList();

        foreach (var entityType in entityTypes)
        {
            var entity = modelBuilder.Entity(entityType.ClrType);

            entity.Property(nameof(IEntity.Id)).ValueGeneratedNever();

            // A trigger stamps both, so a write sends neither and reads back what the database wrote.
            var created = entity.Property(nameof(IEntity.Created)).ValueGeneratedOnAdd().Metadata;
            created.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
            created.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

            var updated = entity.Property(nameof(IEntity.Updated)).ValueGeneratedOnAddOrUpdate().Metadata;
            updated.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
            updated.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
        }
    }

    // MapEnum alone sorts the labels by name; declared here, they keep the C# order and so does ORDER BY.
    private static void ConfigureEnums(ModelBuilder modelBuilder)
    {
        var enumTypes = modelBuilder.Model
            .GetEntityTypes()
            .SelectMany(static entityType => entityType.GetDeclaredProperties())
            .Select(static property => Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType)
            .Where(static type => type.IsEnum)
            .Distinct();

        foreach (var enumType in enumTypes)
            modelBuilder.HasPostgresEnum(enumType.Name, Enum.GetNames(enumType));
    }

    private void ConfigureTenancy(ModelBuilder modelBuilder)
    {
        var tenantEntityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(static type => typeof(ITenantEntity).IsAssignableFrom(type.ClrType))
            .ToList();

        Expression<Func<Guid?>> currentTenant = () => this.userContext.TenantIdOrDefault;

        foreach (var entityType in tenantEntityTypes)
        {
            var row = Expression.Parameter(entityType.ClrType, "row");
            var tenantId = Expression.Convert(Expression.Property(row, nameof(ITenantEntity.TenantId)), typeof(Guid?));
            var entity = modelBuilder.Entity(entityType.ClrType);

            entity.HasQueryFilter(Expression.Lambda(Expression.Equal(tenantId, currentTenant.Body), row));
            entity.HasOne(typeof(Tenant))
                .WithMany()
                .HasForeignKey(nameof(ITenantEntity.TenantId))
                .OnDelete(DeleteBehavior.Restrict);
        }

        var userOwnedEntityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(static type => typeof(IUserOwnedEntity).IsAssignableFrom(type.ClrType))
            .ToList();

        foreach (var entityType in userOwnedEntityTypes)
        {
            modelBuilder.Entity(entityType.ClrType)
                .HasOne(typeof(User))
                .WithMany()
                .HasForeignKey(nameof(IUserOwnedEntity.UserId))
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    private static void ConfigureAccounts(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>()
            .HasOne(typeof(Account))
            .WithMany()
            .HasForeignKey(nameof(Tenant.AccountId))
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserPassword>()
            .HasOne<User>()
            .WithOne()
            .HasForeignKey<UserPassword>(static password => password.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RefreshToken>()
            .HasOne(static token => token.User)
            .WithMany()
            .HasForeignKey(static token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ApiToken>()
            .HasOne(static token => token.User)
            .WithMany()
            .HasForeignKey(static token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<KnownDevice>()
            .HasOne(static device => device.User)
            .WithMany()
            .HasForeignKey(static device => device.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // A link lives ten minutes; whatever it hangs on takes it along.
        modelBuilder.Entity<FileLink>()
            .HasOne(typeof(Tenant))
            .WithMany()
            .HasForeignKey(nameof(FileLink.TenantId))
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<FileLink>()
            .HasOne(typeof(User))
            .WithMany()
            .HasForeignKey(nameof(FileLink.UserId))
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<FileLink>()
            .HasOne(typeof(ApiToken))
            .WithMany()
            .HasForeignKey(nameof(FileLink.ApiTokenId))
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCases(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Case>()
            .HasOne(static @case => @case.ParentCase)
            .WithMany(static @case => @case.ChildCases)
            .HasForeignKey(static @case => @case.ParentCaseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Case>()
            .HasOne(static @case => @case.Contact)
            .WithMany(static contact => contact.Cases)
            .HasForeignKey(static @case => @case.ContactId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureActs(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Act>()
            .HasOne(static act => act.Case)
            .WithMany(static @case => @case.Acts)
            .HasForeignKey(static act => act.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Act>()
            .ToTable(static table => table.HasCheckConstraint(
                "CK_Acts_DirectionWithContact",
                @"(""Direction"" IS NULL) = (""ContactId"" IS NULL)"));

        modelBuilder.Entity<Act>()
            .HasOne(static act => act.Contact)
            .WithMany(static contact => contact.Acts)
            .HasForeignKey(static act => act.ContactId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureFiles(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FileAsset>()
            .HasIndex(static asset => new { asset.TenantId, asset.ActId }, "IX_FileAssets_TenantId_ActId_IsMain")
            .IsUnique()
            .HasFilter(@"""IsMain""");

        modelBuilder.Entity<FileAsset>()
            .HasOne(static asset => asset.Act)
            .WithMany(static act => act.Files)
            .HasForeignKey(static asset => asset.ActId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<FileVersion>()
            .HasOne(static version => version.FileAsset)
            .WithMany(static asset => asset.Versions)
            .HasForeignKey(static version => version.FileAssetId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<FileText>()
            .HasOne(static text => text.FileVersion)
            .WithMany(static version => version.Texts)
            .HasForeignKey(static text => text.FileVersionId)
            .OnDelete(DeleteBehavior.Cascade);

        // The queue.
        modelBuilder.Entity<FileText>()
            .HasIndex(static text => new { text.IsContainer, text.NextAttempt })
            .IsDescending(true, false)
            .HasFilter(@"""State"" = 'Pending'");

        modelBuilder.Entity<FileTextVersion>()
            .HasOne(static version => version.FileText)
            .WithMany(static text => text.Versions)
            .HasForeignKey(static version => version.FileTextId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<FileTextVersion>()
            .HasOne(typeof(User))
            .WithMany()
            .HasForeignKey(nameof(FileTextVersion.FlagRemovedBy))
            .OnDelete(DeleteBehavior.Restrict);

        // The queue of the check.
        modelBuilder.Entity<FileTextVersion>()
            .HasIndex(static version => version.ScreeningDue)
            .HasFilter(@"""Screening"" = 'Pending'");
    }

    private static void ConfigureComments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Comment>()
            .ToTable(static table => table.HasCheckConstraint(
                "CK_Comments_OnACaseOrAnAct",
                @"(""CaseId"" IS NULL) <> (""ActId"" IS NULL)"));

        modelBuilder.Entity<Comment>()
            .HasOne(static comment => comment.Case)
            .WithMany(static @case => @case.Comments)
            .HasForeignKey(static comment => comment.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Comment>()
            .HasOne(static comment => comment.Act)
            .WithMany(static act => act.Comments)
            .HasForeignKey(static comment => comment.ActId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureLabels(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LabelAssignment>()
            .ToTable(static table => table.HasCheckConstraint(
                "CK_LabelAssignments_OnACaseOrAnAct",
                @"(""CaseId"" IS NULL) <> (""ActId"" IS NULL)"));

        modelBuilder.Entity<LabelAssignment>()
            .HasOne(static assignment => assignment.Label)
            .WithMany(static label => label.Assignments)
            .HasForeignKey(static assignment => assignment.LabelId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<LabelAssignment>()
            .HasOne(static assignment => assignment.Case)
            .WithMany(static @case => @case.Labels)
            .HasForeignKey(static assignment => assignment.CaseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<LabelAssignment>()
            .HasOne(static assignment => assignment.Act)
            .WithMany(static act => act.Labels)
            .HasForeignKey(static assignment => assignment.ActId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureAi(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TenantAiSettings>()
            .ToTable(static table => table.HasCheckConstraint(
                "CK_TenantAiSettings_EnabledWithKeyAndCap",
                @"NOT ""IsEnabled"" OR (""KeyHint"" IS NOT NULL AND ""MonthlyCap"" > 0)"));
    }
}
