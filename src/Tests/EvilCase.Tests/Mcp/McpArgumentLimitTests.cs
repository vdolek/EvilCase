using System.Text.Json;
using EvilBrains.EvilCase.Api.Mcp;
using ModelContextProtocol.Protocol;

namespace EvilBrains.EvilCase.Tests.Mcp;

public class McpArgumentLimitTests
{
    [TestCase("add_case_comment", 65_536, true)]
    [TestCase("add_case_comment", 65_000, false)]
    [TestCase("write_file_text", 100_000, false)]
    public void OnlyATextTakesMoreThanARequestOfTheApi(string tool, int length, bool isTooLarge)
    {
        var call = new CallToolRequestParams
        {
            Name = tool,
            Arguments = new Dictionary<string, JsonElement>(StringComparer.Ordinal) { ["text"] = JsonSerializer.SerializeToElement(new string('a', length)) },
        };

        Assert.That(McpArgumentLimit.IsTooLarge(call), Is.EqualTo(isTooLarge));
    }
}
