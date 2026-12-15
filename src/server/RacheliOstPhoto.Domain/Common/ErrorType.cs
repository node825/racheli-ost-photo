namespace RacheliOstPhoto.Domain.Common;

/// <summary>
/// The kind of an expected failure. The Api layer maps each kind to exactly one HTTP status:
/// Validation 400, NotFound 404, Conflict 409, Unauthorized 401, Forbidden 403,
/// Locked 423, Failure 422.
/// </summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    Locked,
    Failure,
}
