using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Admin;

public static class AdminUserErrors
{
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "The email or password is incorrect.");

    /// <summary>The lockout with its end time, so the login screen can show how long to wait.</summary>
    public static LockedError LockedUntil(DateTime lockedUntilUtc, DateTime nowUtc) =>
        new(
            "auth.locked",
            "Too many failed attempts; the account is locked for a short while.",
            lockedUntilUtc,
            RetryAfter: lockedUntilUtc > nowUtc ? lockedUntilUtc - nowUtc : TimeSpan.Zero);

    /// <summary>A validated token whose subject matches no account any more, for example after a database reset.</summary>
    public static readonly Error UnknownAccount =
        Error.Unauthorized("auth.unknown_account", "The token does not belong to a known admin account.");
}
