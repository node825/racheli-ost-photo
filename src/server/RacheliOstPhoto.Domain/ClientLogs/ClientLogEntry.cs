using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.ClientLogs;

/// <summary>A browser-side failure reported to <c>POST /client-logs</c>, so client errors reach the server log.</summary>
public sealed class ClientLogEntry : Entity
{
    public const int MessageMaxLength = 2000;
    public const int UrlMaxLength = 2000;
    public const int UserAgentMaxLength = 500;
    public const int CorrelationIdMaxLength = 64;

    private ClientLogEntry()
    {
        // EF Core materialisation.
    }

    private ClientLogEntry(
        ClientLogLevel level,
        string message,
        string url,
        string userAgent,
        string correlationId,
        DateTime occurredAt)
    {
        Level = level;
        Message = message;
        Url = url;
        UserAgent = userAgent;
        CorrelationId = correlationId;
        OccurredAt = occurredAt;
    }

    public ClientLogLevel Level { get; private set; }

    public string Message { get; private set; } = string.Empty;

    public string Url { get; private set; } = string.Empty;

    public string UserAgent { get; private set; } = string.Empty;

    public string CorrelationId { get; private set; } = string.Empty;

    /// <summary>UTC time reported by the browser, as opposed to <see cref="Entity.CreatedAt"/> when the server stored it.</summary>
    public DateTime OccurredAt { get; private set; }

    public static ClientLogEntry Create(
        ClientLogLevel level,
        string message,
        string? url,
        string? userAgent,
        string? correlationId,
        DateTime occurredAt) =>
        new(
            level,
            Ensure.NotEmpty(message, nameof(message), MessageMaxLength),
            Ensure.Text(url, nameof(url), UrlMaxLength),
            Ensure.Text(userAgent, nameof(userAgent), UserAgentMaxLength),
            Ensure.Text(correlationId, nameof(correlationId), CorrelationIdMaxLength),
            occurredAt);
}
