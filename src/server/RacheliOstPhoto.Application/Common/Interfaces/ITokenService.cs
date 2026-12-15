using RacheliOstPhoto.Domain.Admin;

namespace RacheliOstPhoto.Application.Common.Interfaces;

/// <summary>Issues the admin's bearer token. Implemented with JWT (HS256, 8 hours) in Infrastructure.</summary>
public interface ITokenService
{
    AccessToken CreateAccessToken(AdminUser user);
}

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);
