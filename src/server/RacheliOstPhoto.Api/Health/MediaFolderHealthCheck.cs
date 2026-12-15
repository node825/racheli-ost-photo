using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using RacheliOstPhoto.Infrastructure.Media;
using RacheliOstPhoto.Infrastructure.Options;

namespace RacheliOstPhoto.Api.Health;

/// <summary>Healthy when the media root exists and a small probe file can be written and deleted in it.</summary>
public sealed class MediaFolderHealthCheck(IOptions<MediaOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var root = MediaPaths.ResolveRoot(options.Value);

        if (!Directory.Exists(root))
        {
            return HealthCheckResult.Unhealthy($"Media folder does not exist: {root}");
        }

        var probe = Path.Combine(root, $".health-probe-{Guid.NewGuid():N}.tmp");

        try
        {
            await File.WriteAllBytesAsync(probe, [1], cancellationToken);
            File.Delete(probe);
            return HealthCheckResult.Healthy($"Writable: {root}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return HealthCheckResult.Unhealthy($"Media folder is not writable: {root}", exception);
        }
    }
}
