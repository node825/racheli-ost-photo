using System.Security.Claims;
using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.RateLimiting;
using RacheliOstPhoto.Api.Security;
using RacheliOstPhoto.Application.Auth;
using RacheliOstPhoto.Application.Auth.Commands;
using RacheliOstPhoto.Application.Auth.Queries;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Admin;

namespace RacheliOstPhoto.Api.Endpoints;

/// <summary>Login, logout and "who am I". The server keeps no session: a token is valid until it expires.</summary>
public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/auth").WithTags("Auth");

        group.MapPost("/login", async (LoginRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken)).ToHttpResult(http))
            .WithName("Login")
            .WithSummary("Exchanges the admin email and password for a bearer token. Rate limited to 10 per minute per IP.")
            .Accepts<LoginRequest>("application/json")
            .Produces<LoginResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status423Locked)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .RequireRateLimiting(RateLimitPolicies.Login);

        group.MapPost("/logout", () => TypedResults.NoContent())
            .WithName("Logout")
            .WithSummary("Ends the session. The server is stateless, so the client discards its token; nothing is stored here.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization(AuthPolicies.AdminOnly);

        group.MapGet("/me", async (ClaimsPrincipal user, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                user.TryGetAdminId(out var adminId)
                    ? (await sender.Send(new GetCurrentAdminQuery(adminId), cancellationToken)).ToHttpResult(http)
                    : ApiProblems.FromError(AdminUserErrors.UnknownAccount, http))
            .WithName("GetCurrentAdmin")
            .WithSummary("The signed-in admin: email and last login.")
            .Produces<AdminUserDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization(AuthPolicies.AdminOnly);

        return api;
    }
}

/// <summary>The login body as the client sends it; the endpoint maps it to <see cref="LoginCommand"/>.</summary>
public sealed record LoginRequest(string Email, string Password)
{
    /// <summary>Records print every member by default; the password must never appear in a log or a message.</summary>
    public override string ToString() => $"{nameof(LoginRequest)} {{ Email = {Email}, Password = *** }}";
}
