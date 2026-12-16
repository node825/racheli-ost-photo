namespace RacheliOstPhoto.Api.Middleware;

/// <summary>
/// A browser that cancels a request (navigation, a React StrictMode remount) is not a server fault. The resulting
/// cancellation ends here as 499, so the request log shows one information line instead of a 500 with a stack trace.
/// A cancellation the client did not cause still reaches the exception handler.
/// </summary>
public sealed class ClientAbortMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            }
        }
    }
}
