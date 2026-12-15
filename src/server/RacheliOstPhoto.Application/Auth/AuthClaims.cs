namespace RacheliOstPhoto.Application.Auth;

/// <summary>
/// The claims inside the admin access token. Infrastructure writes them when it issues a token and the Api reads
/// them when it validates one, so the names live here, where both outer layers can see them.
/// </summary>
public static class AuthClaims
{
    /// <summary>The admin's id.</summary>
    public const string Subject = "sub";

    public const string Email = "email";

    public const string Role = "role";

    /// <summary>A random id per token; lets a token be identified in a log without quoting the token itself.</summary>
    public const string TokenId = "jti";

    /// <summary>The only role in this system. The <c>AdminOnly</c> policy requires it.</summary>
    public const string AdminRole = "admin";
}
