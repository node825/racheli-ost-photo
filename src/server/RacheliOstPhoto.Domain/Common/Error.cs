namespace RacheliOstPhoto.Domain.Common;

/// <summary>
/// An expected business failure. <see cref="Code"/> is a stable dot-separated key such as <c>photo.not_found</c>
/// that the client translates; <see cref="Message"/> is a default English text for logs and API documentation.
/// The server never emits user-facing Hebrew.
/// </summary>
public record Error(string Code, ErrorType Type, string Message)
{
    /// <summary>The "no error" marker carried by successful results.</summary>
    public static readonly Error None = new(string.Empty, ErrorType.Failure, string.Empty);

    public static Error Validation(string code, string message) => new(code, ErrorType.Validation, message);

    public static Error NotFound(string code, string message) => new(code, ErrorType.NotFound, message);

    public static Error Conflict(string code, string message) => new(code, ErrorType.Conflict, message);

    public static Error Unauthorized(string code, string message) => new(code, ErrorType.Unauthorized, message);

    public static Error Forbidden(string code, string message) => new(code, ErrorType.Forbidden, message);

    public static Error Locked(string code, string message) => new(code, ErrorType.Locked, message);

    public static Error Failure(string code, string message) => new(code, ErrorType.Failure, message);
}

/// <summary>
/// A validation failure that names the offending fields. Each value is the list of error codes for that field,
/// for example <c>{ "phone": ["booking.phone.invalid"] }</c>; the client renders them next to the field.
/// </summary>
public sealed record ValidationError(IReadOnlyDictionary<string, string[]> FieldErrors)
    : Error("validation.failed", ErrorType.Validation, "One or more fields are invalid.");

/// <summary>
/// A lockout (HTTP 423) that says when it ends, so the client can tell the admin how long to wait and the
/// response can carry a <c>Retry-After</c> header. <see cref="RetryAfter"/> is measured by the caller's clock.
/// </summary>
public sealed record LockedError(string Code, string Message, DateTime LockedUntilUtc, TimeSpan RetryAfter)
    : Error(Code, ErrorType.Locked, Message);
