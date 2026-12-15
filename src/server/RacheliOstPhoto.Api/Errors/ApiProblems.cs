using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Api.Errors;

/// <summary>
/// The one place that shapes RFC 9457 ProblemDetails for this API: every error response carries
/// <c>errorCode</c> (an i18n key the client translates) and <c>traceId</c> (the request's correlation id).
/// </summary>
public static class ApiProblems
{
    public const string TypeBaseUri = "https://racheliostphoto.example/errors/";
    public const string ErrorCodeKey = "errorCode";
    public const string TraceIdKey = "traceId";
    public const string LockedUntilKey = "lockedUntil";
    public const string RetryAfterSecondsKey = "retryAfterSeconds";

    /// <summary>Maps a business <see cref="Error"/> to its HTTP response.</summary>
    public static IResult FromError(Error error, HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(http);

        var extensions = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            [ErrorCodeKey] = error.Code,
            [TraceIdKey] = http.TraceIdentifier,
        };

        if (error is ValidationError validation)
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>(validation.FieldErrors, StringComparer.Ordinal),
                detail: error.Message,
                instance: http.Request.Path,
                title: TitleFor(ErrorType.Validation),
                type: TypeBaseUri + TypeSlugFor(ErrorType.Validation),
                extensions: extensions);
        }

        if (error is LockedError locked)
        {
            // Both the body and the standard header say when to try again; the client shows the remaining time.
            var retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(locked.RetryAfter.TotalSeconds));
            extensions[LockedUntilKey] = locked.LockedUntilUtc.ToString("O", CultureInfo.InvariantCulture);
            extensions[RetryAfterSecondsKey] = retryAfterSeconds;
            http.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        }

        return TypedResults.Problem(
            detail: error.Message,
            instance: http.Request.Path,
            statusCode: StatusCodeFor(error.Type),
            title: TitleFor(error.Type),
            type: TypeBaseUri + TypeSlugFor(error.Type),
            extensions: extensions);
    }

    /// <summary>Builds a ProblemDetails for infrastructure-level failures (rate limiting, unhandled exceptions).</summary>
    public static ProblemDetails Create(int statusCode, string title, string typeSlug, string errorCode, string? detail, HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(http);

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Type = TypeBaseUri + typeSlug,
            Detail = detail,
            Instance = http.Request.Path,
        };

        problem.Extensions[ErrorCodeKey] = errorCode;
        problem.Extensions[TraceIdKey] = http.TraceIdentifier;
        return problem;
    }

    /// <summary>
    /// Applied to every ProblemDetails the framework writes, including bare status codes such as an unknown route:
    /// guarantees <c>traceId</c>, an <c>errorCode</c> and a <c>type</c> are always present.
    /// </summary>
    public static void Customize(ProblemDetailsContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var problem = context.ProblemDetails;
        var status = problem.Status ?? context.HttpContext.Response.StatusCode;

        // The framework fills traceId with the W3C Activity id; the contract is the correlation id, so replace it.
        problem.Extensions[TraceIdKey] = context.HttpContext.TraceIdentifier;
        problem.Extensions.TryAdd(ErrorCodeKey, DefaultErrorCodeFor(status));
        problem.Type ??= TypeBaseUri + DefaultTypeSlugFor(status);
    }

    public static int StatusCodeFor(ErrorType type) =>
        type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Locked => StatusCodes.Status423Locked,
            _ => StatusCodes.Status422UnprocessableEntity,
        };

    private static string TitleFor(ErrorType type) =>
        type switch
        {
            ErrorType.Validation => "Validation failed",
            ErrorType.NotFound => "Not found",
            ErrorType.Conflict => "Conflict",
            ErrorType.Unauthorized => "Unauthorized",
            ErrorType.Forbidden => "Forbidden",
            ErrorType.Locked => "Locked",
            _ => "Request could not be processed",
        };

    private static string TypeSlugFor(ErrorType type) =>
        type switch
        {
            ErrorType.Validation => "validation",
            ErrorType.NotFound => "not-found",
            ErrorType.Conflict => "conflict",
            ErrorType.Unauthorized => "unauthorized",
            ErrorType.Forbidden => "forbidden",
            ErrorType.Locked => "locked",
            _ => "failure",
        };

    private static string DefaultErrorCodeFor(int status) =>
        status switch
        {
            StatusCodes.Status400BadRequest => "request.invalid",
            StatusCodes.Status401Unauthorized => "auth.unauthorized",
            StatusCodes.Status403Forbidden => "auth.forbidden",
            StatusCodes.Status404NotFound => "resource.not_found",
            StatusCodes.Status405MethodNotAllowed => "request.method_not_allowed",
            StatusCodes.Status413PayloadTooLarge => "request.too_large",
            StatusCodes.Status415UnsupportedMediaType => "request.unsupported_media_type",
            StatusCodes.Status429TooManyRequests => "rate_limit.exceeded",
            StatusCodes.Status500InternalServerError => "server.unhandled",
            _ => "request.failed",
        };

    private static string DefaultTypeSlugFor(int status) =>
        status switch
        {
            StatusCodes.Status400BadRequest => "validation",
            StatusCodes.Status401Unauthorized => "unauthorized",
            StatusCodes.Status403Forbidden => "forbidden",
            StatusCodes.Status404NotFound => "not-found",
            StatusCodes.Status429TooManyRequests => "rate-limit",
            StatusCodes.Status500InternalServerError => "server",
            _ => "failure",
        };
}
