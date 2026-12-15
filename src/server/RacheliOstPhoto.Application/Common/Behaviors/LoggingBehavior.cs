using System.Diagnostics;
using Microsoft.Extensions.Logging;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Common.Behaviors;

/// <summary>
/// Logs the request name, elapsed time and outcome of every command and query. Request contents are never logged,
/// so personal data from booking requests stays out of the log files.
/// </summary>
internal sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, PipelineNext<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var started = Stopwatch.GetTimestamp();

        var response = await next();

        var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;

        if (response is Result { IsFailure: true } failure)
        {
            logger.LogWarning("{Request} failed with {ErrorCode} in {ElapsedMs:0.0} ms", requestName, failure.Error.Code, elapsedMs);
        }
        else
        {
            logger.LogInformation("{Request} handled in {ElapsedMs:0.0} ms", requestName, elapsedMs);
        }

        return response;
    }
}
