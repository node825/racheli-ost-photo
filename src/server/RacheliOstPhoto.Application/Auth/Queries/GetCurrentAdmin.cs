using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Auth.Queries;

/// <summary>
/// The account behind a validated token. The id is the token's subject claim, read by the endpoint, not client
/// input, so there is no validator: an id that matches no account answers 401 and the client signs in again.
/// </summary>
public sealed record GetCurrentAdminQuery(Guid AdminId) : IRequest<Result<AdminUserDto>>;

internal sealed class GetCurrentAdminHandler(IAppDbContext db) : IRequestHandler<GetCurrentAdminQuery, Result<AdminUserDto>>
{
    public async Task<Result<AdminUserDto>> Handle(GetCurrentAdminQuery request, CancellationToken cancellationToken)
    {
        var admin = await db.AdminUsers.FirstOrDefaultAsync(user => user.Id == request.AdminId, cancellationToken);

        return admin is null
            ? Result.Failure<AdminUserDto>(AdminUserErrors.UnknownAccount)
            : Result.Success(admin.ToDto());
    }
}
