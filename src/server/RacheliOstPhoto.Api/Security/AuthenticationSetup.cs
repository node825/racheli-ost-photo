using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RacheliOstPhoto.Application.Auth;
using RacheliOstPhoto.Infrastructure.Options;

namespace RacheliOstPhoto.Api.Security;

/// <summary>
/// JWT bearer authentication plus the single authorization policy. The bearer settings derive from the validated
/// <see cref="JwtOptions"/>, the same options the token issuer reads, so issuer, audience and key cannot drift apart.
/// </summary>
public static class AuthenticationSetup
{
    /// <summary>How far a token may be past its expiry and still be accepted, to absorb small clock differences.</summary>
    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddApiAuthentication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Configured through the container rather than inline, so the bearer handler sees the bound and validated options.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) => ConfigureBearer(bearer, jwt.Value));

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.AdminOnly, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(AuthClaims.Role, AuthClaims.AdminRole));

        return services;
    }

    private static void ConfigureBearer(JwtBearerOptions bearer, JwtOptions jwt)
    {
        // Keep claim names as issued ("sub", "email", "role") instead of the long legacy URIs.
        bearer.MapInboundClaims = false;

        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = ClockSkew,
            NameClaimType = AuthClaims.Email,
            RoleClaimType = AuthClaims.Role,
        };
    }
}
