using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.RateLimiting;
using RacheliOstPhoto.Application.ClientLogs.Commands;
using RacheliOstPhoto.Application.Common.Dispatcher;

namespace RacheliOstPhoto.Api.Endpoints;

public static class ClientLogEndpoints
{
    public static RouteGroupBuilder MapClientLogEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/client-logs").WithTags("Client logs");

        group.MapPost("/", async (RecordClientLogCommand command, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
            {
                // A browser that did not pass its own id gets the request's correlation id, so the two logs line up.
                var withCorrelation = string.IsNullOrWhiteSpace(command.CorrelationId)
                    ? command with { CorrelationId = http.TraceIdentifier }
                    : command;

                return (await sender.Send(withCorrelation, cancellationToken)).ToAcceptedResult(http);
            })
            .WithName("RecordClientLog")
            .WithSummary("Records a browser-side error so it reaches the server log. Rate limited to 30 per minute per IP.")
            .Accepts<RecordClientLogCommand>("application/json")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.ClientLogs);

        return api;
    }
}
