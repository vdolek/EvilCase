using System.Net;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.App.ErrorDialog;
using Microsoft.JSInterop;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class UnexpectedErrorTests
{
    private static readonly Exception[] Expected =
    [
        new HttpRequestException("lost"),
        new TaskCanceledException(),
        new ApiException(HttpStatusCode.NotFound, responseBody: null),

        // The dialog opened where the response arrived.
        new ApiException(HttpStatusCode.InternalServerError, responseBody: null),
        new JSException("TypeError: Failed to fetch dynamically imported module"),
        new AggregateException(new OperationCanceledException()),
    ];

    private static readonly Exception[] Unexpected =
    [
        new InvalidOperationException("broken"),
        new JSException("TypeError: x is not a function"),
        new AggregateException(new NotSupportedException()),
    ];

    [TestCaseSource(nameof(Expected))]
    public void AFailureThePageExpectsOpensNoDialog(Exception exception)
    {
        Assert.That(UnexpectedError.Opens(exception), Is.False);
    }

    [TestCaseSource(nameof(Unexpected))]
    public void AnUnexpectedExceptionOpensTheDialog(Exception exception)
    {
        Assert.That(UnexpectedError.Opens(exception), Is.True);
    }
}
