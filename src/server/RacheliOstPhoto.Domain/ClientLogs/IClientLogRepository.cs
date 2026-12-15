namespace RacheliOstPhoto.Domain.ClientLogs;

/// <summary>Append-only: client log entries are written by the API and read in the log files, never edited.</summary>
public interface IClientLogRepository
{
    void Add(ClientLogEntry entry);
}
