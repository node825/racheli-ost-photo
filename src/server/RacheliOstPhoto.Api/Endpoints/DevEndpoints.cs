namespace RacheliOstPhoto.Api.Endpoints;

/// <summary>Development and test helpers. Never mapped in Production.</summary>
public static class DevEndpoints
{
    public static IEndpointRouteBuilder MapDevEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiEndpoints.BasePath + "/dev").WithTags("Dev");

        group.MapGet("/throw", Throw)
            .WithName("DevThrow")
            .WithSummary("Throws on purpose, to show the 500 ProblemDetails with traceId and the matching log line.")
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return app;
    }

    private static IResult Throw() =>
        throw new InvalidOperationException("Forced failure from GET /api/v1/dev/throw to demonstrate the error pipeline.");
}
