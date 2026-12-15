using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RacheliOstPhoto.Application.Auth;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Infrastructure.Options;

namespace RacheliOstPhoto.Infrastructure.Security;

/// <summary>
/// Issues the admin's access token: an HS256 JWT signed with <c>Jwt:Secret</c>, valid for <c>Jwt:LifetimeHours</c>.
/// The Api validates the same issuer, audience and key, so the two sides can only agree through <see cref="JwtOptions"/>.
/// </summary>
internal sealed class JwtTokenService : ITokenService
{
    // The handler is stateless and safe to share; one instance serves every login.
    private static readonly JsonWebTokenHandler Handler = new();

    private readonly JwtOptions _options;
    private readonly SigningCredentials _signingCredentials;
    private readonly IClock _clock;

    public JwtTokenService(IOptions<JwtOptions> options, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(options);

        _options = options.Value;
        _clock = clock;
        _signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret)),
            SecurityAlgorithms.HmacSha256);
    }

    public AccessToken CreateAccessToken(AdminUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var issuedAt = _clock.UtcNow;
        var expiresAt = issuedAt.AddHours(_options.LifetimeHours);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = issuedAt,
            NotBefore = issuedAt,
            Expires = expiresAt,
            SigningCredentials = _signingCredentials,
            Claims = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                [AuthClaims.Subject] = user.Id.ToString(),
                [AuthClaims.Email] = user.Email,
                [AuthClaims.Role] = AuthClaims.AdminRole,
                [AuthClaims.TokenId] = Guid.NewGuid().ToString("N"),
            },
        };

        return new AccessToken(Handler.CreateToken(descriptor), expiresAt);
    }
}
