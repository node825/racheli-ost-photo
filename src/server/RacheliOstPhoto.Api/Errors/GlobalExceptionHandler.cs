using Microsoft.AspNetCore.Diagnostics;

namespace RacheliOstPhoto.Api.Errors;

/// <summary>
/// The last line of defence (layer 4): logs the exception with the correlation id and answers
/// 500 ProblemDetails that carries only <c>traceId</c> and <c>errorCode</c>. Exception text leaves the server
/// in Development only. Bodies the framework could not bind are the one exception: they stay 400.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // A body the framework could not read (malformed JSON, a wrong type, a payload over the limit) is the
        // client's mistake, not a server fault: it keeps the status the framework chose (400 or 413), is logged
        // as a warning, and still comes back as ProblemDetails with errorCode and traceId.
        if (exception is BadHttpRequestException badRequest)
        {
            logger.LogWarning("Rejected request body for {Method} {Path}: {Reason}", httpContext.Request.Method, httpContext.Request.Path, badRequest.Message);

            httpContext.Response.StatusCode = badRequest.StatusCode;

            var rejected = ApiProblems.Create(
                badRequest.StatusCode,
                badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge ? "Payload too large" : "Invalid request",
                badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge ? "payload-too-large" : "validation",
                badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge ? "request.too_large" : "request.invalid",
                environment.IsDevelopment() ? badRequest.Message : null,
                httpContext);

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = rejected,
                Exception = exception,
            });
        }

        logger.LogError(exception, "Unhandled exception while handling {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var problem = ApiProblems.Create(
            StatusCodes.Status500InternalServerError,
            "Unexpected error",
            "server",
            "server.unhandled",
            environment.IsDevelopment() ? exception.Message : null,
            httpContext);

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
