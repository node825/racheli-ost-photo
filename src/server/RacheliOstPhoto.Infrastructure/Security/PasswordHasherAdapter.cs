using Microsoft.AspNetCore.Identity;
using RacheliOstPhoto.Application.Common.Interfaces;

namespace RacheliOstPhoto.Infrastructure.Security;

/// <summary>PBKDF2 hashing through ASP.NET Core Identity's hasher, without the rest of Identity.</summary>
internal sealed class PasswordHasherAdapter : IPasswordHasher
{
    // The Identity hasher takes a user argument it never reads; one shared placeholder keeps the API honest.
    private static readonly object Placeholder = new();

    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(Placeholder, password);

    public bool Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(Placeholder, passwordHash, password)
            is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
}
