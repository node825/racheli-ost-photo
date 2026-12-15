using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Domain.Admin;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

internal sealed class AdminUserRepository(AppDbContext context) : Repository<AdminUser>(context), IAdminUserRepository
{
    public Task<AdminUser?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = AdminUser.NormalizeEmail(email);
        return Set.FirstOrDefaultAsync(user => user.Email == normalized, cancellationToken);
    }

    public Task<bool> AnyAsync(CancellationToken cancellationToken) => Set.AnyAsync(cancellationToken);
}
