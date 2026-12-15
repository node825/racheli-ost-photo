using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Admin;

/// <summary>
/// The single admin account. Five failed logins lock it for fifteen minutes; the password hash is produced
/// and verified by the infrastructure layer and never logged.
/// </summary>
public sealed class AdminUser : Entity
{
    public const int MaxFailedLoginAttempts = 5;
    public const int EmailMaxLength = 200;
    public const int PasswordHashMaxLength = 500;

    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private AdminUser()
    {
        // EF Core materialisation.
    }

    private AdminUser(string email, string passwordHash)
    {
        Email = email;
        PasswordHash = passwordHash;
    }

    /// <summary>Stored lower-cased so lookups are case-insensitive.</summary>
    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public int FailedLoginCount { get; private set; }

    public DateTime? LockedUntil { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public static string NormalizeEmail(string email) =>
        Ensure.NotEmpty(email, nameof(email), EmailMaxLength).ToUpperInvariant().ToLowerInvariant();

    public static AdminUser Create(string email, string passwordHash) =>
        new(NormalizeEmail(email), Ensure.NotEmpty(passwordHash, nameof(passwordHash), PasswordHashMaxLength));

    public bool IsLockedAt(DateTime nowUtc) => LockedUntil is { } until && until > nowUtc;

    /// <summary>Counts a failed attempt and locks the account when the limit is reached.</summary>
    public void RegisterFailedLogin(DateTime nowUtc)
    {
        FailedLoginCount++;

        if (FailedLoginCount >= MaxFailedLoginAttempts)
        {
            LockedUntil = nowUtc + LockoutDuration;
            FailedLoginCount = 0;
        }
    }

    public void RegisterSuccessfulLogin(DateTime nowUtc)
    {
        FailedLoginCount = 0;
        LockedUntil = null;
        LastLoginAt = nowUtc;
    }

    public void ChangePasswordHash(string passwordHash) =>
        PasswordHash = Ensure.NotEmpty(passwordHash, nameof(passwordHash), PasswordHashMaxLength);
}
