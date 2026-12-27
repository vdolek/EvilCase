using System.Diagnostics;
using System.Reflection;
using System.Threading.RateLimiting;
using DotNetEnv;
using EvilBrains.EvilCase.Api;
using EvilBrains.EvilCase.Api.Contract.ApiTokens;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Api.HealthChecks;
using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Business;
using EvilBrains.EvilCase.Business.Tracing;
using EvilBrains.EvilCase.Data;
using EvilBrains.EvilCase.Files;
using EvilBrains.EvilCase.Host;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Npgsql;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

// Before CreateBuilder, which snapshots the environment. NoClobber keeps a real
// variable; TraversePath walks up from bin/ to the project.
if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), Environments.Development, StringComparison.OrdinalIgnoreCase))
    Env.Load(Path.Combine(AppContext.BaseDirectory, ".env"), LoadOptions.NoClobber().TraversePath());

var builder = WebApplication.CreateBuilder(args);

// Every request body; an endpoint that takes more raises the cap for itself.
builder.WebHost.ConfigureKestrel(static options => options.Limits.MaxRequestBodySize = 64 * 1024);

if (!builder.Environment.IsDevelopment())
    builder.Services.Configure<ConsoleLoggerOptions>(static options => options.FormatterName = ConsoleFormatterNames.Json);

builder.Services.Configure<JsonConsoleFormatterOptions>(
    static options =>
    {
        options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
        options.UseUtcTimestamp = true;
    });

builder.Services.Configure<SimpleConsoleFormatterOptions>(static options => options.TimestampFormat = "HH:mm:ss ");

// Pinned over the configuration: below Warning, hosting logs the query string a file link's secret travels in,
// and the MCP server the tool results that carry the link.
string[] pinnedCategories = ["Microsoft.AspNetCore.Hosting.Diagnostics", "ModelContextProtocol"];

builder.Services.PostConfigure<LoggerFilterOptions>(
    options =>
    {
        // A rule of one provider beats a rule of all, so each provider named gets its own.
        var providers = options.Rules
            .Select(static rule => rule.ProviderName)
            .Append(element: null)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        foreach (var category in pinnedCategories)
        {
            foreach (var rule in options.Rules.Where(rule => rule.CategoryName?.StartsWith(category, StringComparison.OrdinalIgnoreCase) == true).ToList())
                options.Rules.Remove(rule);

            foreach (var provider in providers)
                options.Rules.Add(new LoggerFilterRule(provider, category, LogLevel.Warning, filter: null));
        }
    });

// The exporter reads every setting from the standard OTEL_* variables.
var otlp = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
var version = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(
        resource => resource
            .AddService("evilcase", serviceVersion: version)
            .AddAttributes(
            [
                new("deployment.environment.name", builder.Environment.EnvironmentName),

                // In Kubernetes the pod name.
                new("host.name", Environment.MachineName),
            ]))
    .WithLogging(
        logging =>
        {
            if (otlp)
                logging.AddOtlpExporter();
        },
        static options =>
        {
            options.IncludeFormattedMessage = true;
            options.IncludeScopes = true;
        })
    .WithTracing(
        tracing =>
        {
            tracing
                .SetSampler(new TraceSampler())
                .AddSource("Microsoft.AspNetCore")
                .AddSource(Spans.SourceName)
                .AddSource("System.Net.Http")
                .AddNpgsql()
                .AddProcessor<QueryStringRedaction>()
                .AddProcessor<OutgoingRequestSpans>();

            if (otlp)
                tracing.AddOtlpExporter();
        });

builder.Services.Configure<ForwardedHeadersOptions>(
    options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        // The proxy is another container, so its address is not loopback; where its range is known, only it is trusted.
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();

        var knownProxyNetworks = builder.Configuration.GetSection("EvilBrains:EvilCase:Hosting:KnownProxyNetworks");

        // A single value binds to no list, which would trust every address.
        if (!string.IsNullOrEmpty(knownProxyNetworks.Value))
            throw new InvalidOperationException("EvilBrains:EvilCase:Hosting:KnownProxyNetworks is a list: set its entries as KnownProxyNetworks__0, KnownProxyNetworks__1 and so on.");

        foreach (var network in knownProxyNetworks.Get<List<string>>() ?? [])
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));

        // With both lists empty the middleware trusts every address.
        if (options.KnownIPNetworks.Count == 0 && builder.Configuration.GetValue("EvilBrains:EvilCase:Hosting:BehindReverseProxy", defaultValue: false))
            throw new InvalidOperationException("EvilBrains:EvilCase:Hosting:BehindReverseProxy needs the proxy's address range in KnownProxyNetworks, such as KnownProxyNetworks__0=10.244.0.0/16.");

        // Only the entry the proxy itself appended is read.
        options.ForwardLimit = 1;
    });

const string apiReferencePath = "/scalar";

// Per address; the sign-in lockout is the other half.
var loginWindow = new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) };

var refreshWindow = new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) };

var authWindow = new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) };

// What a caller can make expensive: signing in, refreshing and every write under /api/auth, signed-in
// ones included. Nothing else, reads and health probes included.
builder.Services.AddRateLimiter(
    options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
            context =>
            {
                // Before the prefix below, which would otherwise swallow both.
                if (context.Request.Path.StartsWithSegments(AuthRoute.LoginPath, StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetFixedWindowLimiter("login|" + ClientAddress(context), _ => loginWindow);

                if (context.Request.Path.StartsWithSegments(AuthRoute.RefreshPath, StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetFixedWindowLimiter("refresh|" + ClientAddress(context), _ => refreshWindow);

                if (context.Request.Path.StartsWithSegments(AuthRoute.Path, StringComparison.OrdinalIgnoreCase)
                    && !HttpMethods.IsGet(context.Request.Method)
                    && !HttpMethods.IsHead(context.Request.Method))
                {
                    return RateLimitPartition.GetFixedWindowLimiter("auth|" + ClientAddress(context), _ => authWindow);
                }

                return RateLimitPartition.GetNoLimiter("unlimited");
            });

        options.OnRejected = static async (context, _) =>
        {
            // Rounded up: truncation would answer a sub-second remainder with "Retry-After: 0".
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        };
    });

// Both providers default to CompressionLevel.Fastest. JSON only: a stored file is served as it is, ranges included.
builder.Services.AddResponseCompression(
    static options =>
    {
        options.EnableForHttps = true;
        options.Providers.Add<BrotliCompressionProvider>();
        options.Providers.Add<GzipCompressionProvider>();
        options.MimeTypes = ["application/json", "application/problem+json"];
    });

builder.Services.AddEvilCaseAuth();
builder.Services.AddEvilCaseFiles();

builder.Services.AddEvilCaseApi();

// An outgoing request carries no trace context to a certificate authority.
DistributedContextPropagator.Current = DistributedContextPropagator.CreateNoOutputPropagator();

var app = builder.Build();

// Resolved ahead of the migrations, so a misconfigured KnownProxyNetworks stops the host first.
_ = app.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

// Off where the schema is rolled out separately.
if (app.Configuration.GetValue("EvilBrains:EvilCase:Database:MigrateOnStartup", defaultValue: true))
{
    try
    {
        await app.MigrateEvilCaseDatabase(CancellationToken.None);
    }
    catch (Exception exception)
    {
        app.Logger.LogCritical(exception, "Database migration failed, the application will not start");

        // Flushes the batching log exporter, which would not ship the entry before the process dies.
        await app.DisposeAsync();

        throw;
    }
}

// After the migrations, before anything is served.
await app.SeedEvilCaseUser(CancellationToken.None);

// After the administrator: the sample data hangs on the tenant the seed creates.
if (app.Configuration.GetValue("EvilBrains:EvilCase:Database:SeedSampleData", defaultValue: false))
    await app.SeedEvilCaseSampleData(CancellationToken.None);

if (app.Configuration.GetValue("EvilBrains:EvilCase:Hosting:BehindReverseProxy", defaultValue: false))
    app.UseForwardedHeaders();

// Outside the exception handler, so a failed request logs the status the handler answered with.
app.UseMiddleware<RequestLoggingMiddleware>();

// Ahead of everything that can answer under /api.
app.UseMiddleware<ApiCacheControlMiddleware>();

// The API only: static assets come precompressed from MapStaticAssets. An answer that carries a secret stays
// uncompressed, against BREACH; /mcp is outside the branch.
app.UseWhen(
    static context => context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        && !context.Request.Path.StartsWithSegments(ApiTokenRoute.Path, StringComparison.OrdinalIgnoreCase),
    static branch => branch.UseResponseCompression());

app.UseExceptionHandler();

// A response that ends with a bare status, such as the 401 challenge or the 429 rejection, gets Problem Details.
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
    app.UseHsts();

// Scalar loads from a CDN with an inline script the CSP blocks. The carve-out holds
// only where Scalar is mapped; elsewhere /scalar is a frontend page.
app.UseWhen(
    context => !app.Environment.IsDevelopment()
        || !context.Request.Path.StartsWithSegments(apiReferencePath, StringComparison.OrdinalIgnoreCase),
    static branch => branch.UseMiddleware<SecurityHeadersMiddleware>());

if (app.Configuration.GetValue("EvilBrains:EvilCase:Hosting:HttpsRedirection", defaultValue: true))
{
    // Probes usually arrive over plain HTTP; a redirect carries no body and counts as a failed probe.
    app.UseWhen(
        static context => !context.Request.Path.StartsWithSegments(HealthCheckPaths.Prefix, StringComparison.OrdinalIgnoreCase),
        static branch => branch.UseHttpsRedirection());
}

// So / hits the compressed static-asset endpoint; the fallback serves index.html uncompressed.
app.Use(
    static async (context, next) =>
    {
        if (context.Request.Path == "/")
            context.Request.Path = "/index.html";

        await next(context);
    });

// Ahead of routing, rate limiting and authentication: a rejected write signs nobody in.
app.UseMiddleware<CrossSiteWriteMiddleware>();

app.UseRouting();

// Behind the forwarded headers, so a partition is the caller's address rather than the proxy's.
app.UseRateLimiter();

// Explicit: the builder's implicit UseAuthentication runs ahead of the whole pipeline,
// before forwarded headers.
app.UseAuthentication();

app.UseEvilCaseApiTokenBoundary();
app.UseAuthorization();

// Replaces UseBlazorFrameworkFiles, whose /_framework branch would terminate ahead of it.
// Anonymous: the sign-in page needs its assets.
app.MapStaticAssets().AllowAnonymous();

app.MapEvilCaseApi();

if (app.Environment.IsDevelopment())
    app.MapEvilCaseApiReference();

app.MapFallbackToFile("index.html").AllowAnonymous();

await app.RunAsync();

static string ClientAddress(HttpContext context)
{
    return ClientPartition.ForAddress(context.Connection.RemoteIpAddress);
}
