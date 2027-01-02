using System.Diagnostics;
using System.Net;
using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Ai.Providers;
using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Ai;

public class AiGatewayTests
{
    private const string Reply = """
        {
          "id": "msg_1", "type": "message", "role": "assistant", "model": "claude-haiku-5-5",
          "content": [{ "type": "text", "text": "The answer." }],
          "stop_reason": "end_turn", "stop_sequence": null,
          "usage": { "input_tokens": 10, "cache_read_input_tokens": 300, "cache_creation_input_tokens": 2000, "output_tokens": 7 }
        }
        """;

    [Test]
    public async Task TheListedModelsCarryTheirAnnouncedEnd()
    {
        using var http = new StubProviderHttp(
            body: """
                {
                  "data": [
                    { "type": "model", "id": "claude-haiku-5-5", "display_name": "Claude Haiku 5.5", "created_at": "2026-10-01T00:00:00Z", "retires_at": null },
                    { "type": "model", "id": "claude-opus-5-6", "display_name": "Claude Opus 5.6", "created_at": "2026-12-01T00:00:00Z", "retires_at": "2027-06-30T20:00:00Z" }
                  ],
                  "has_more": false, "first_id": "claude-haiku-5-5", "last_id": "claude-opus-5-6"
                }
                """);

        var models = await Gateway(http).ListModels(AiProvider.Anthropic, "key", CancellationToken.None);

        Assert.That(
            models,
            Is.EqualTo<AiProviderModel>(
            [
                new() { Id = "claude-haiku-5-5", RetiresAt = null },
                new() { Id = "claude-opus-5-6", RetiresAt = new(2027, 6, 30, 20, 0, 0, DateTimeKind.Utc) },
            ]));
    }

    [TestCase(HttpStatusCode.Unauthorized, "authentication_error", AiProviderFailure.KeyRejected)]
    [TestCase(HttpStatusCode.Forbidden, "permission_error", AiProviderFailure.KeyRejected)]
    [TestCase(HttpStatusCode.TooManyRequests, "rate_limit_error", AiProviderFailure.Unavailable)]
    [TestCase((HttpStatusCode)529, "overloaded_error", AiProviderFailure.Unavailable)]
    [TestCase(HttpStatusCode.NotFound, "not_found_error", AiProviderFailure.ModelNotFound)]
    [TestCase(HttpStatusCode.RequestEntityTooLarge, "request_too_large", AiProviderFailure.RequestRejected)]
    public async Task ARefusalNamesItsFailureAndNothingOfTheAnswer(HttpStatusCode status, string type, AiProviderFailure failure)
    {
        using var http = new StubProviderHttp(status, $$"""{ "type": "error", "error": { "type": "{{type}}", "message": "quoted request" } }""");

        var exception = await Assert.ThrowsAsync<AiProviderException>(async () => await Gateway(http).ListModels(AiProvider.Anthropic, "key", CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.Failure, Is.EqualTo(failure));
            Assert.That(exception!.Message, Does.Not.Contain("quoted request"));
        }
    }

    [Test]
    public async Task AProviderOutOfReachIsUnavailable()
    {
        using var http = new StubProviderHttp();

        var exception = await Assert.ThrowsAsync<AiProviderException>(async () => await Gateway(http).ListModels(AiProvider.Anthropic, "key", CancellationToken.None));

        Assert.That(exception!.Failure, Is.EqualTo(AiProviderFailure.Unavailable));
    }

    // The codes and the messages are those of the documentation (Errors, Rate limits).
    [TestCase(HttpStatusCode.TooManyRequests, """{ "type": "rate_limit_error", "message": "You have reached your API usage limits: …", "details": { "error_code": "enforced_spend_limit_reached" } }""")]
    [TestCase(HttpStatusCode.BadRequest, """{ "type": "invalid_request_error", "message": "You have reached your specified API usage limits. You will regain access on 2027-02-01 at 00:00 UTC." }""")]
    [TestCase(HttpStatusCode.BadRequest, """{ "type": "invalid_request_error", "message": "You have reached your specified workspace API usage limits." }""")]
    [TestCase(HttpStatusCode.PaymentRequired, """{ "type": "billing_error", "message": "Check your payment details." }""")]
    public async Task ASpentAccountIsToldFromALimitOfRequests(HttpStatusCode status, string error)
    {
        using var http = new StubProviderHttp(status, $$"""{ "type": "error", "error": {{error}} }""");
        using var client = Gateway(http).CreateChatClient(AiProvider.Anthropic, "key", "claude-haiku-5-5");

        var exception = await Assert.ThrowsAsync<AiProviderException>(async () => await client.GetResponseAsync("Question"));

        Assert.That(exception!.Failure, Is.EqualTo(AiProviderFailure.SpendLimitReached));
    }

    [Test]
    public void ACancelledCallStaysCancelled()
    {
        using var http = new StubProviderHttp(body: Reply);
        using var client = Gateway(http).CreateChatClient(AiProvider.Anthropic, "key", "claude-haiku-5-5");

        Assert.That(
            async () => await client.GetResponseAsync("Question", options: null, new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public async Task TheKindsOfTokensDoNotOverlap()
    {
        using var http = new StubProviderHttp(body: Reply);
        var gateway = Gateway(http);
        using var client = gateway.CreateChatClient(AiProvider.Anthropic, "key", "claude-haiku-5-5");

        var response = await client.GetResponseAsync("Question");

        Assert.That(
            gateway.ReadTokens(AiProvider.Anthropic, response.Usage!),
            Is.EqualTo(new AiTokens { Input = 10, CacheRead = 300, CacheWrite = 2000, Output = 7 }));
    }

    [Test]
    public async Task AnErrorInsideAStreamNamesItsFailure()
    {
        using var http = new StubProviderHttp(
            body: """
                event: error
                data: {"type":"error","error":{"type":"overloaded_error","message":"Overloaded"}}


                """,
            mediaType: "text/event-stream");
        using var client = Gateway(http).CreateChatClient(AiProvider.Anthropic, "key", "claude-haiku-5-5");

        var exception = await Assert.ThrowsAsync<AiProviderException>(async () => await client.GetStreamingResponseAsync("Question").ToChatResponseAsync());

        Assert.That(exception!.Failure, Is.EqualTo(AiProviderFailure.Unavailable));
    }

    [Test]
    public async Task TheSpanOfACallCarriesTheModelAndTheTokensAndNoText()
    {
        var spans = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = static source => string.Equals(source.Name, AiTelemetry.SourceName, StringComparison.Ordinal),
            Sample = static (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Add,
        };
        ActivitySource.AddActivityListener(listener);

        using var http = new StubProviderHttp(body: Reply);
        using var client = Gateway(http).CreateChatClient(AiProvider.Anthropic, "key", "claude-haiku-5-5");

        await client.GetResponseAsync("The question.");

        var tags = spans.Single().TagObjects.ToDictionary(static tag => tag.Key, static tag => tag.Value?.ToString(), StringComparer.Ordinal);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(tags["gen_ai.request.model"], Is.EqualTo("claude-haiku-5-5"));
            Assert.That(tags["gen_ai.usage.input_tokens"], Is.EqualTo("2310"));
            Assert.That(tags["gen_ai.usage.output_tokens"], Is.EqualTo("7"));
            Assert.That(tags.Values, Has.None.Contains("The question.").And.None.Contains("The answer."), "a span never holds a text");
        }
    }

    private static AiGateway Gateway(StubProviderHttp http)
    {
        return new([new AnthropicProviderClient(http)], Options.Create(new AiSettings()));
    }
}
