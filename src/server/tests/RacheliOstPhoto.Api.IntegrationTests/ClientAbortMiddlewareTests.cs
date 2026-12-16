using Microsoft.AspNetCore.Http;
using RacheliOstPhoto.Api.Middleware;

namespace RacheliOstPhoto.Api.IntegrationTests;

public class ClientAbortMiddlewareTests
{
    [Fact]
    public async Task CancelledByTheClient_EndsAs499_WithoutAnException()
    {
        var context = new DefaultHttpContext { RequestAborted = new CancellationToken(canceled: true) };
        var middleware = new ClientAbortMiddleware(_ => throw new TaskCanceledException());

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status499ClientClosedRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task CancelledByTheServer_StillReachesTheExceptionHandler()
    {
        var middleware = new ClientAbortMiddleware(_ => throw new TaskCanceledException());

        await Assert.ThrowsAsync<TaskCanceledException>(() => middleware.InvokeAsync(new DefaultHttpContext()));
    }
}
