using Serilog.Context;

namespace RacheliOstPhoto.Api.Middleware;

/// <summary>
/// One id follows a request from the browser to the log file and back: taken from the
/// <c>X-Correlation-Id</c> header when the client sent one, generated otherwise, echoed on every response,
/// pushed into the Serilog context, and used as <c>traceId</c> in ProblemDetails.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";
    private const int MinLength = 8;
    private const int MaxLength = 64;
    private const int GeneratedLength = 12;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = IncomingId(context) ?? Guid.NewGuid().ToString("N")[..GeneratedLength];

        context.TraceIdentifier = correlationId;

        // Set when the response starts, so the header survives a Response.Clear() by the exception handler.
        context.Response.OnStarting(static state =>
        {
            var http = (HttpContext)state;
            http.Response.Headers[HeaderName] = http.TraceIdentifier;
            return Task.CompletedTask;
        }, context);

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }

    /// <summary>Accepts a client-supplied id only when it is a plain token of sensible length.</summary>
    private static string? IncomingId(HttpContext context)
    {
        var value = context.Request.Headers[HeaderName].ToString().Trim();

        if (value.Length is < MinLength or > MaxLength)
        {
            return null;
        }

        return value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') ? value : null;
    }
}
