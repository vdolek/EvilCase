# EvilBrains.Logging.AspNetCore

Server half of the logging pipeline. The wire contract lives in `EvilBrains.Logging.Contract`, the browser half in `EvilBrains.Logging.WebAssembly`.

## Setup

Everything logs through `ILogger`; the host's `Program.cs` configures the OpenTelemetry export, which includes scopes. The variables are in `deploy/README.md`, and no `appsettings.*.json` sets an exporter, which `TelemetryEndpointTests` pins.

- `services.AddClientLogWriter(clientCategory)` — registers `IClientLogWriter`. The category names the deployment the browser logs are recorded under, not the library.
- `app.UseRequestContextLogging()` — first in the pipeline, so every event of a request carries the caller's identifiers.

The completion event of a request and its level come from `RequestLoggingMiddleware` of the host.

## Request context

`RequestContextLoggingMiddleware` reads `X-Request-Id`, `X-Correlation-Id`, `X-Session-Id` and `X-Machine-Id`. Headers are untrusted: a single well-formed GUID is accepted and re-formatted, anything else yields no property at all (no `unknown` placeholder). They go into a logging scope as `XRequestId`, `XCorrelationId`, `XSessionId` and `XMachineId`.

The `X` prefix keeps them clear of `RequestId`, which ASP.NET Core puts into its own scope with the `TraceIdentifier`.

## ClientLogWriter

Logs a `ClientLogEntry` as an event of the server. The endpoint is anonymous, so the whole payload is hostile input:

- The parsed message template is the allow-list of property names. A property the template does not reference is dropped, and so is any name in `ReservedLogPropertyNames`.
- A template renders only when each of its holes binds a client value of its own, at most `ClientLogEntry.MaxProperties` (16) and none aligned wider than 64; any other template logs its raw text under `{ClientMessage}`. Alignment and format are not applied: the values arrive rendered.
- Every string is sanitized — template, property values, category, URL and exception text — truncated to its contract maximum and stripped of control characters, so the plain text console cannot be forged. `Sanitize` accepts null: the payload is JSON, and a null inside the property dictionary passes model validation, which covers properties and never dictionary values.
- The batch is written outside the execution context of the upload. The upload's scopes and span would otherwise attach its `RequestPath` and trace beside the entry's own properties, and an exporter does not deduplicate names.
- The event timestamp is the server clock; the browser value is kept as `ClientTimestamp`. Browser clocks are arbitrary and would corrupt the timeline.
- `AppSource = Client` is set on the event.
- `RequestId` and `CorrelationId` from the entry are accepted only as GUIDs and re-formatted. An entry written while an API call was in flight therefore shares an identifier with the server side of that call. An entry written outside a call has none and takes the identifiers of the upload that carried it — correlate those through `XSessionId`, `XMachineId`, `ClientUrl` and `ClientTimestamp`.
- `ClientUrl` keeps the path and drops the query and fragment, which carry search text.
- Browser exception text arrives as a `ClientLogException`.
