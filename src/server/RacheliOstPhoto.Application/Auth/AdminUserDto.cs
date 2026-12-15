using RacheliOstPhoto.Domain.Admin;

namespace RacheliOstPhoto.Application.Auth;

/// <summary>What the admin area shows about the signed-in account. The password hash never leaves the server.</summary>
public sealed record AdminUserDto(string Email, DateTime? LastLoginAt);

internal static class AdminUserMappings
{
    public static AdminUserDto ToDto(this AdminUser admin) => new(admin.Email, admin.LastLoginAt);
}
