using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Admin;

public interface IAdminUserRepository : IRepository<AdminUser>
{
    /// <summary>Looks up by normalised email (see <see cref="AdminUser.NormalizeEmail"/>).</summary>
    Task<AdminUser?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    Task<bool> AnyAsync(CancellationToken cancellationToken);
}
