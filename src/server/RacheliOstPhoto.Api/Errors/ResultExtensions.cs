using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Api.Errors;

/// <summary>Turns a handler's <see cref="Result"/> into an HTTP response. An endpoint is "build request, Send, map".</summary>
public static class ResultExtensions
{
    /// <summary>200 with the value, or the ProblemDetails for the error.</summary>
    public static IResult ToHttpResult<TValue>(this Result<TValue> result, HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : ApiProblems.FromError(result.Error, http);
    }

    /// <summary>204, or the ProblemDetails for the error.</summary>
    public static IResult ToNoContentResult(this Result result, HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.NoContent() : ApiProblems.FromError(result.Error, http);
    }

    /// <summary>201 with the value (and an optional Location), or the ProblemDetails for the error.</summary>
    public static IResult ToCreatedResult<TValue>(this Result<TValue> result, HttpContext http, string? location = null)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.Created(location, result.Value) : ApiProblems.FromError(result.Error, http);
    }

    /// <summary>201 with the value and a Location built from it (typically the collection path plus the new id).</summary>
    public static IResult ToCreatedResult<TValue>(this Result<TValue> result, HttpContext http, Func<TValue, string> location)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(location);
        return result.IsSuccess ? TypedResults.Created(location(result.Value), result.Value) : ApiProblems.FromError(result.Error, http);
    }

    /// <summary>202 with no body, or the ProblemDetails for the error.</summary>
    public static IResult ToAcceptedResult(this Result result, HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.Accepted((string?)null) : ApiProblems.FromError(result.Error, http);
    }
}
