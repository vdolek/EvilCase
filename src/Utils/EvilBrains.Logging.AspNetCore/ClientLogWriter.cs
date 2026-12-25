using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;
using EvilBrains.Logging.Contract;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace EvilBrains.Logging.AspNetCore;

/// <summary>
/// The entry is untrusted: the template is the allow-list of properties, and the event time is the server clock.
/// </summary>
internal sealed partial class ClientLogWriter(ILogger logger) : IClientLogWriter
{
    private const int MaxAlignmentWidth = 64;

    private const string OriginalFormatPropertyName = "{OriginalFormat}";

    public async Task Write(ClientLogBatch batch, HttpContext upload)
    {
        var uploadIdentifiers = RequestContextIdentifiers.Read(upload);

        Task written;

        // Outside the upload's logging scopes and span: they would attach the upload's properties, such as
        // RequestPath, beside the entry's own of the same name.
        using (ExecutionContext.SuppressFlow())
        {
            written = Task.Run(
                () =>
                {
                    // A null element passes validation, which covers properties and never collection elements.
                    foreach (var entry in batch.Entries.OfType<ClientLogEntry>())
                        this.Write(entry, uploadIdentifiers);
                },
                CancellationToken.None);
        }

        await written;
    }

    private void Write(ClientLogEntry entry, Dictionary<string, object?> uploadIdentifiers)
    {
        var level = ToLogLevel(entry.Level);
        if (!logger.IsEnabled(level))
            return;

        var (message, properties) = Bind(Sanitize(entry.MessageTemplate, ClientLogEntry.MessageTemplateMaxLength), entry.Properties);

        properties.Add(new(AppSource.PropertyName, AppSource.Client));

        var identifiers = new Dictionary<string, object?>(uploadIdentifiers, StringComparer.Ordinal);
        SetIdentifier(identifiers, RequestContextPropertyNames.RequestId, entry.RequestId);
        SetIdentifier(identifiers, RequestContextPropertyNames.CorrelationId, entry.CorrelationId);
        properties.AddRange(identifiers);

        properties.Add(new("ClientTimestamp", entry.Timestamp.ToString("O", CultureInfo.InvariantCulture)));

        if (entry.Category is not null)
            properties.Add(new("ClientCategory", Sanitize(entry.Category, ClientLogEntry.CategoryMaxLength)));

        if (entry.Url is not null)
            properties.Add(new("ClientUrl", Sanitize(entry.Url.Split('?', '#')[0], ClientLogEntry.UrlMaxLength)));

        var exception = entry.Exception is null
            ? null
            : new ClientLogException(Sanitize(entry.Exception, ClientLogEntry.ExceptionMaxLength));

        logger.Log(level, default, properties, exception, (_, _) => message);
    }

    private static (string Message, List<KeyValuePair<string, object?>> Properties) Bind(string template, IReadOnlyDictionary<string, string>? values)
    {
        var message = new StringBuilder();
        var properties = new List<KeyValuePair<string, object?>>();
        var bound = new HashSet<string>(StringComparer.Ordinal);
        var position = 0;

        foreach (Match token in TokenRegex.Matches(template))
        {
            message.Append(template, position, token.Index - position);
            position = token.Index + token.Length;

            if (token.Value is "{{" or "}}")
            {
                message.Append(token.Value[0]);
                continue;
            }

            var name = token.Groups["name"].Value;
            var alignment = token.Groups["alignment"];

            // A hole without a client value of its own would render a server property, a value again, or wide padding.
            if (values is null
                || properties.Count == ClientLogEntry.MaxProperties
                || (alignment.Success && !(int.TryParse(alignment.ValueSpan, CultureInfo.InvariantCulture, out var width) && width is >= -MaxAlignmentWidth and <= MaxAlignmentWidth))
                || ReservedLogPropertyNames.Contains(name)
                || !bound.Add(name)
                || !values.TryGetValue(name, out var value))
            {
                return (template, [new("ClientMessage", template), new(OriginalFormatPropertyName, "{ClientMessage}")]);
            }

            var sanitized = Sanitize(value, ClientLogEntry.PropertyValueMaxLength);

            message.Append(sanitized ?? "null");
            properties.Add(new(name, sanitized));
        }

        message.Append(template, position, template.Length - position);
        properties.Add(new(OriginalFormatPropertyName, template));

        return (message.ToString(), properties);
    }

    /// <summary>
    /// An unparseable value leaves the upload's own identifier in place.
    /// </summary>
    private static void SetIdentifier(Dictionary<string, object?> identifiers, string name, string? value)
    {
        if (Guid.TryParse(value, out var id))
            identifiers[name] = id.ToString("D", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Control characters are stripped so a browser cannot forge lines in the plain text console.
    /// The value is nullable because the payload is JSON: a null inside the property dictionary passes
    /// model validation, which covers properties and never dictionary values.
    /// </summary>
    [return: NotNullIfNotNull(nameof(value))]
    private static string? Sanitize(string? value, int maxLength)
    {
        if (value is null)
            return null;

        var text = ClientLogText.Truncate(value, maxLength);

        return text.Any(char.IsControl) ? string.Concat(text.Where(static x => !char.IsControl(x))) : text;
    }

    private static LogLevel ToLogLevel(ClientLogLevel level)
    {
        return level switch
        {
            ClientLogLevel.Verbose => LogLevel.Trace,
            ClientLogLevel.Debug => LogLevel.Debug,
            ClientLogLevel.Information => LogLevel.Information,
            ClientLogLevel.Warning => LogLevel.Warning,
            ClientLogLevel.Error => LogLevel.Error,
            ClientLogLevel.Fatal => LogLevel.Critical,

            // The level is browser input, so a value outside the enum is not unreachable.
            _ => LogLevel.Information,
        };
    }

    [GeneratedRegex(@"\{\{|\}\}|\{[@$]?(?<name>\w+)(,(?<alignment>-?\d+))?(:[^{}]*)?\}", RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TokenRegex { get; }
}
