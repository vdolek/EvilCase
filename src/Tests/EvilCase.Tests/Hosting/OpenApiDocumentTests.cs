using System.Net;
using System.Text.Json;
using EvilBrains.EvilCase.Domain.Acts;

namespace EvilBrains.EvilCase.Tests.Hosting;

/// <summary>
/// The host runs as Testing, so this is the document outside Development.
/// </summary>
public class OpenApiDocumentTests
{
    [Test]
    public async Task TheDocumentIsAnonymousAndDeclaresTheBearerScheme()
    {
        await using var host = new EvilCaseHost();
        using var client = host.CreateClient();

        using var response = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var scheme = document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "an integration reads the contract before it holds a token");
            Assert.That(scheme.GetProperty("type").GetString(), Is.EqualTo("http"));
            Assert.That(scheme.GetProperty("scheme").GetString(), Is.EqualTo("bearer"));
        }
    }

    [Test]
    public async Task AnEnumIsDocumentedAsAStringOfItsMemberNames()
    {
        await using var host = new EvilCaseHost();
        using var client = host.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative)));

        // ActStatus is nullable wherever a request or a response carries it.
        var schema = document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("ActStatus");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(schema.GetProperty("type").GetString(), Is.EqualTo("string"));
            Assert.That(
                schema.GetProperty("enum").EnumerateArray().Select(static name => name.GetString()),
                Is.EqualTo(Enum.GetNames<ActStatus>()),
                "the component lists the names alone, null stands at the property");
        }
    }
}
