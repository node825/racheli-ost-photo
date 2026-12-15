using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Auth.Commands;

/// <summary>
/// Exchanges the admin's email and password for a bearer token. An unknown email and a wrong password answer the
/// same 401, so the API never confirms which emails exist; five failures lock the account for fifteen minutes (423).
/// </summary>
public sealed record LoginCommand(string Email, string Password) : IRequest<Result<LoginResponseDto>>
{
    /// <summary>Records print every member by default; the password must never appear in a log or a message.</summary>
    public override string ToString() => $"{nameof(LoginCommand)} {{ Email = {Email}, Password = *** }}";
}

/// <summary>Shape checks only; whether the credentials are right is the handler's business.</summary>
internal sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty().WithErrorCode("auth.email.required")
            .EmailAddress().WithErrorCode("auth.email.invalid")
            .MaximumLength(AdminUser.EmailMaxLength).WithErrorCode("auth.email.too_long");

        RuleFor(command => command.Password)
            .NotEmpty().WithErrorCode("auth.password.required");
    }
}

internal sealed class LoginHandler(
    IAdminUserRepository adminUsers,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IClock clock,
    IUnitOfWork unitOfWork)
    : IRequestHandler<LoginCommand, Result<LoginResponseDto>>
{
    public async Task<Result<LoginResponseDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var admin = await adminUsers.GetByEmailAsync(request.Email, cancellationToken);
        if (admin is null)
        {
            return Result.Failure<LoginResponseDto>(AdminUserErrors.InvalidCredentials);
        }

        var now = clock.UtcNow;

        // A locked account is refused before the password is even looked at, so guessing cannot go on during the lock.
        if (admin.IsLockedAt(now))
        {
            return Result.Failure<LoginResponseDto>(AdminUserErrors.LockedUntil(admin.LockedUntil!.Value, now));
        }

        if (!passwordHasher.Verify(admin.PasswordHash, request.Password))
        {
            admin.RegisterFailedLogin(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            // The attempt that trips the lock already answers 423, so the login screen can show the lockout at once.
            return Result.Failure<LoginResponseDto>(
                admin.IsLockedAt(now)
                    ? AdminUserErrors.LockedUntil(admin.LockedUntil!.Value, now)
                    : AdminUserErrors.InvalidCredentials);
        }

        admin.RegisterSuccessfulLogin(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var accessToken = tokenService.CreateAccessToken(admin);
        return Result.Success(new LoginResponseDto(accessToken.Token, accessToken.ExpiresAtUtc));
    }
}
