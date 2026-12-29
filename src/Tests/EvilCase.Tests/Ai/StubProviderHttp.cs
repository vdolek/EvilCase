using System.Net;
using System.Text;

namespace EvilBrains.EvilCase.Tests.Ai;

/// <summary>
/// Answers every request to a provider with one response, or fails to connect where there is none.
/// </summary>
internal sealed class StubProviderHttp(HttpStatusCode status = HttpStatusCode.OK, string? body = null, string mediaType = "application/json")
    : HttpMessageHandler, IHttpClientFactory
{
    public HttpClient CreateClient(string name)
    {
        return new(this, disposeHandler: false);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return body is null
            ? throw new HttpRequestException("No route to the provider.")
            : new(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
    }
}
