using System.Net;
using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Comments;
using EvilBrains.EvilCase.App.Components;
using Microsoft.AspNetCore.Components.Web;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class CommentsCardRenderTests
{
    [Test]
    public async Task ACommentOverTheRequestCapIsReportedAsTooLong()
    {
        await using var ctx = FrontendContext.Create();

        var component = ctx.Render<CommentsCard>(static parameters => parameters
            .Add(static card => card.Title, "Komentáře")
            .Add(static card => card.Placeholder, "Komentář")
            .Add(static card => card.LoadComments, static _ => Task.FromResult<IReadOnlyList<CommentItem>>([]))
            .Add(static card => card.AddComment, static (_, _) => Task.FromException(new ApiException(HttpStatusCode.RequestEntityTooLarge, responseBody: null)))
            .Add(static card => card.SaveComment, static (_, _, _) => Task.CompletedTask)
            .Add(static card => card.DeleteComment, static (_, _) => Task.CompletedTask));

        await component.Find("#comment-new-body").ChangeAsync("Dlouhý text");
        await component.Find("#comment-new button").ClickAsync(new MouseEventArgs());

        await component.WaitForAssertionAsync(
            () => Assert.That(
                component.Find("#comment-new [role=alert]").TextContent,
                Does.Contain("příliš dlouhý"),
                "a retry cannot help, so the form names the length"));
    }
}
