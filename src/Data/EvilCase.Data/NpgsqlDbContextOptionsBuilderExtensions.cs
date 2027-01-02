using EvilBrains.EvilCase.Domain.Acts;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.ApiTokens;
using EvilBrains.EvilCase.Domain.Cases;
using EvilBrains.EvilCase.Domain.Contacts;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Domain.Labels;
using EvilBrains.EvilCase.Domain.Users;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Npgsql.NameTranslation;

namespace EvilBrains.EvilCase.Data;

public static class NpgsqlDbContextOptionsBuilderExtensions
{
    // Nothing references the migrations assembly at compile time — it references this one — so it is
    // loaded by name and the host carries it into its output through a project reference.
    private const string MigrationsAssemblyName = "EvilBrains.EvilCase.Data.Migrations";

    private const string MigrationsHistoryTableName = "_MigrationsHistory";

    // One instance: EF compares the enum mappings when it picks its internal service provider.
    private static readonly NpgsqlNullNameTranslator EnumNameTranslator = new();

    /// <summary>
    /// Runtime and design time must configure this identically: a mismatched history table would send
    /// EF to the default __EFMigrationsHistory, where it would find nothing and re-apply every migration,
    /// and a missing enum mapping would leave Npgsql unable to read or write the enum's column.
    /// </summary>
    public static NpgsqlDbContextOptionsBuilder UseEvilCaseMigrations(this NpgsqlDbContextOptionsBuilder builder)
    {
        builder.MigrationsAssembly(MigrationsAssemblyName);
        builder.MigrationsHistoryTable(MigrationsHistoryTableName);

        MapEnums(builder);

        return builder;
    }

    // The type and its labels carry the C# names unchanged.
    private static void MapEnums(NpgsqlDbContextOptionsBuilder builder)
    {
        builder.MapEnum<ActDirection>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<ActStatus>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<AiModelTier>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<AiProvider>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<AiProviderStop>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<AiPurpose>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<ApiTokenScope>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<CaseStatus>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<ContactKind>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<FileLinkKind>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<FileTextReason>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<FileTextScreening>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<FileTextSource>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<FileTextState>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<LabelColor>(nameTranslator: EnumNameTranslator);
        builder.MapEnum<UserRole>(nameTranslator: EnumNameTranslator);
    }
}
