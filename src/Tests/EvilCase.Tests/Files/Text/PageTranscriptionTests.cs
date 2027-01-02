using EvilBrains.EvilCase.Business.Files.Text;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Tests.Files.Text;

public class PageTranscriptionTests
{
    [Test]
    public void ThePageIsDataOfTheUserAndTheModelHasNoTools()
    {
        var page = new DataContent(new byte[] { 1, 2, 3 }, "image/png");

        var messages = PageTranscription.Messages(page);
        var options = PageTranscription.Options();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(messages.Select(static message => message.Role), Is.EqualTo([ChatRole.System, ChatRole.User]));
            Assert.That(messages[^1].Contents, Is.EqualTo([page]), "only the page stands in the user's message");
            Assert.That(options.Tools, Is.Null.Or.Empty, "a document could call a tool");
        }
    }
}
