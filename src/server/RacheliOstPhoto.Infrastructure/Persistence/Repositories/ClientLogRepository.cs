using RacheliOstPhoto.Domain.ClientLogs;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

internal sealed class ClientLogRepository(AppDbContext context) : IClientLogRepository
{
    public void Add(ClientLogEntry entry) => context.ClientLogEntries.Add(entry);
}
