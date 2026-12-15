using System.Security.Claims;
using RacheliOstPhoto.Application.Auth;

namespace RacheliOstPhoto.Api.Security;

/// <summary>Reads the admin id out of a validated token's principal.</summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>True when the subject claim is present and is a GUID; false when the token carries no usable subject.</summary>
    public static bool TryGetAdminId(this ClaimsPrincipal user, out Guid adminId)
    {
        ArgumentNullException.ThrowIfNull(user);
        return Guid.TryParse(user.FindFirst(AuthClaims.Subject)?.Value, out adminId);
    }
}
