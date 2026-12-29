using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Tests.Ai;

public class AiCapTests
{
    [TestCase(0, 50, AiCapState.Free)]
    [TestCase("39.9999", 50, AiCapState.Free)]
    [TestCase(40, 50, AiCapState.Warning)]
    [TestCase("49.9999", 50, AiCapState.Warning)]
    [TestCase(50, 50, AiCapState.Reached)]
    [TestCase(51, 50, AiCapState.Reached)]
    [TestCase(0, 0, AiCapState.Reached)]
    public void TheCapWarnsFromEightyPercentAndStopsAtAll(decimal spent, decimal cap, AiCapState expected)
    {
        Assert.That(AiCap.State(spent, cap), Is.EqualTo(expected));
    }
}
