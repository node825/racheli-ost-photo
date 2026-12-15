namespace RacheliOstPhoto.Api.Security;

/// <summary>Authorization policy names. Endpoints reference these constants, never the literal strings.</summary>
public static class AuthPolicies
{
    /// <summary>An authenticated caller whose token carries the admin role. Every admin endpoint requires it.</summary>
    public const string AdminOnly = "AdminOnly";
}
