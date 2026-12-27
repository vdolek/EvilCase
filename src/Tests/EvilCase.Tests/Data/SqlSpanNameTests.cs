using EvilBrains.EvilCase.Data;
using Npgsql;

namespace EvilBrains.EvilCase.Tests.Data;

public class SqlSpanNameTests
{
    [Test]
    public void ACommandIsNamedByItsOperationAndFirstTable()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SqlSpanName.Of("SELECT f.\"Id\" FROM \"FileAssets\" AS f INNER JOIN \"Acts\" AS a ON f.\"ActId\" = a.\"Id\""), Is.EqualTo("SELECT FileAssets"));
            Assert.That(SqlSpanName.Of("-- a tag\nSELECT count(*)::int FROM (SELECT 1 FROM \"Cases\" AS c) AS s"), Is.EqualTo("SELECT Cases"));
            Assert.That(SqlSpanName.Of("INSERT INTO \"Comments\" (\"Id\", \"Body\") VALUES (@p0, @p1)"), Is.EqualTo("INSERT Comments"));
            Assert.That(SqlSpanName.Of("UPDATE \"Contacts\" AS c SET \"Name\" = @p WHERE c.\"Id\" = @id"), Is.EqualTo("UPDATE Contacts"));
            Assert.That(SqlSpanName.Of("DELETE FROM \"Labels\" AS l WHERE l.\"Id\" = @id"), Is.EqualTo("DELETE Labels"));
            Assert.That(SqlSpanName.Of("SELECT 1 WHERE @a = 'moved into \"Jan Novák\"'"), Is.EqualTo("SELECT"), "a span name never holds a literal");
            Assert.That(SqlSpanName.Of("SELECT CASE WHEN @x THEN 'moved into \"Novak\"' END FROM \"Acts\""), Is.EqualTo("SELECT Acts"), "a span name never holds a literal");
            Assert.That(SqlSpanName.Of("SELECT 1 FROM \"public\".\"Cases\""), Is.EqualTo("SELECT public.Cases"));
            Assert.That(SqlSpanName.Of(" "), Is.EqualTo("postgresql"));
        }
    }

    [TestCase("SELECT 'it''s from \"Secret\"'")]
    [TestCase("SELECT E'it\\'s from \"Secret\"'")]
    [TestCase("SELECT $$from \"Secret\"$$")]
    [TestCase("SELECT $tag$from $$ \"Secret\" from \"Secret\"$tag$")]
    [TestCase("SELECT 1 -- from \"Secret\"")]
    [TestCase("SELECT 1 /* /* nested */ from \"Secret\" */")]
    [TestCase("SELECT 'without an end from \"Secret\"")]
    public void ALiteralAndACommentStayOutOfTheName(string sql)
    {
        Assert.That(SqlSpanName.Of(sql), Is.EqualTo("SELECT"));
    }

    [Test]
    public void AQuotedNameThatLooksLikeALiteralOrACommentHidesNothing()
    {
        Assert.That(SqlSpanName.Of("SELECT 1 AS \"it's -- /*\" FROM \"Cases\""), Is.EqualTo("SELECT Cases"));
    }

    [Test]
    public void ABatchIsNamedByItsDistinctCommands()
    {
        using var batch = new NpgsqlBatch
        {
            BatchCommands =
            {
                new NpgsqlBatchCommand("INSERT INTO \"Acts\" VALUES (@a)"),
                new NpgsqlBatchCommand("INSERT INTO \"Comments\" VALUES (@b)"),
                new NpgsqlBatchCommand("INSERT INTO \"Comments\" VALUES (@c)"),
            },
        };

        Assert.That(SqlSpanName.Of(batch), Is.EqualTo("INSERT Acts, INSERT Comments"));
    }
}
