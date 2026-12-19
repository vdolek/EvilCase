using System.Linq.Expressions;
using EvilBrains.EvilCase.Data.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Data;

public static class LikeExtensions
{
    /// <summary>
    /// The escape character every <c>LIKE</c> in the application passes to the database.
    /// </summary>
    public const string LikeEscape = "\\";

    private static readonly Expression<Func<string?, string, bool>> MarkLike = static (mark, compactPattern) =>
        mark != null
            && EF.Functions.ILike(DatabaseFunctions.Unaccent(mark.Replace(" ", "")), DatabaseFunctions.Unaccent(compactPattern), LikeEscape);

    /// <summary>
    /// The pattern a search term takes: the term itself, anywhere in the column.
    /// </summary>
    public static string ContainsLikePattern(this string value)
    {
        return $"%{value.Trim().EscapeLikeWildcards()}%";
    }

    /// <summary>
    /// The rows the predicate matches or whose file mark the pattern matches. A file mark compares without
    /// spaces on both sides: "10 A 1/2025" and "10A 1/2025" are one mark.
    /// </summary>
    public static IQueryable<TEntity> WhereOrMarkLike<TEntity>(
        this IQueryable<TEntity> rows, Expression<Func<TEntity, bool>> predicate, Expression<Func<TEntity, string?>> mark, string pattern)
    {
        var compactPattern = pattern.Replace(" ", "", StringComparison.Ordinal);

        // A captured variable, so EF sends the pattern as a query parameter.
        Expression<Func<string>> parameter = () => compactPattern;
        var row = predicate.Parameters[0];
        var body = Expression.OrElse(predicate.Body, Expression.Invoke(MarkLike, Expression.Invoke(mark, row), parameter.Body));

        return rows.Where(Expression.Lambda<Func<TEntity, bool>>(body, row));
    }

    public static string EscapeLikeWildcards(this string value)
    {
        return value
            .Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
    }
}
