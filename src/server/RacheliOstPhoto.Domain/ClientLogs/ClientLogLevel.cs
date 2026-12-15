namespace RacheliOstPhoto.Domain.ClientLogs;

/// <summary>Severity of a log entry posted by the browser. Only Error and above are sent in production.</summary>
public enum ClientLogLevel
{
    Info,
    Warning,
    Error,
}
