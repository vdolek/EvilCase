using EvilBrains.EvilCase.Domain.Cases;
using EvilBrains.EvilCase.Domain.Enums;

namespace EvilBrains.EvilCase.Tests.Enums;

public class EnumNameTests
{
    [TestCase("1")]
    [TestCase("+1")]
    [TestCase("closed")]
    [TestCase("CLOSED")]
    [TestCase("Active,Closed")]
    [TestCase(" Closed")]
    [TestCase("")]
    [TestCase(null)]
    public void OnlyOneExactMemberNameParses(string? text)
    {
        Assert.That(EnumName.ParseOrDefault<CaseStatus>(text), Is.Null);
    }

    [Test]
    public void TheExactNameParses()
    {
        Assert.That(EnumName.Parse<CaseStatus>("Closed"), Is.EqualTo(CaseStatus.Closed));
    }
}
