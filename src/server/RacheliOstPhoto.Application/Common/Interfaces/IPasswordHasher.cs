namespace RacheliOstPhoto.Application.Common.Interfaces;

/// <summary>Hashes and verifies the admin password. Implemented with ASP.NET Core's PBKDF2 hasher.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}
