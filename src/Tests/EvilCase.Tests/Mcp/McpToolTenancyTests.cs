using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.Api.Mcp;
using EvilBrains.EvilCase.Business.Cases;
using EvilBrains.EvilCase.Tests.Data;
using ModelContextProtocol;

namespace EvilBrains.EvilCase.Tests.Mcp;

/// <summary>
/// The tools over the real business services: what the tenant filter keeps out of REST stays out of a tool.
/// </summary>
public class McpToolTenancyTests : TenantFixture
{
    private static readonly DateOnly Day = new(2026, 10, 30);

    [Test]
    public async Task ACaseOfAnotherTenantIsNotFoundThroughATool()
    {
        await using var other = await TestTenant.Create();
        var otherCase = await other.AddCase(Day, title: "Cizí spis");
        var reader = new CaseReader(this.Tenant.Session);

        Assert.That(
            async () => await CaseTools.GetCase(reader, otherCase.Id, CancellationToken.None),
            Throws.InstanceOf<McpException>().With.Message.Contains(CaseProblems.NotFound),
            "a case id alone never reaches another tenant's case through a tool");
    }
}
