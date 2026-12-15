using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Tests.Admin;

/// <summary>The lockout rules: five failures lock for fifteen minutes, a successful login clears everything.</summary>
public class AdminUserTests
{
    private static readonly DateTime Now = new(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_StoresTheEmailLowerCased()
    {
        var admin = AdminUser.Create("Admin@Example.com", "hash");

        Assert.Equal("admin@example.com", admin.Email);
        Assert.Equal(0, admin.FailedLoginCount);
        Assert.Null(admin.LockedUntil);
    }

    [Fact]
    public void NormalizeEmail_TrimsAndLowerCases()
    {
        Assert.Equal("admin@example.com", AdminUser.NormalizeEmail("  ADMIN@Example.COM  "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizeEmail_MissingValue_Throws(string? email)
    {
        Assert.Throws<DomainException>(() => AdminUser.NormalizeEmail(email!));
    }

    [Fact]
    public void Create_EmptyPasswordHash_Throws()
    {
        Assert.Throws<DomainException>(() => AdminUser.Create("admin@example.com", " "));
    }

    [Fact]
    public void ChangePasswordHash_ReplacesTheHash_AndRejectsAnEmptyOne()
    {
        var admin = NewAdmin();

        admin.ChangePasswordHash("new-hash");
        Assert.Equal("new-hash", admin.PasswordHash);

        Assert.Throws<DomainException>(() => admin.ChangePasswordHash(""));
        Assert.Equal("new-hash", admin.PasswordHash);
    }

    [Fact]
    public void RegisterFailedLogin_FourFailures_CountButDoNotLock()
    {
        var admin = NewAdmin();

        Fail(admin, AdminUser.MaxFailedLoginAttempts - 1);

        Assert.Equal(AdminUser.MaxFailedLoginAttempts - 1, admin.FailedLoginCount);
        Assert.Null(admin.LockedUntil);
        Assert.False(admin.IsLockedAt(Now));
    }

    [Fact]
    public void RegisterFailedLogin_FifthFailure_LocksForFifteenMinutesAndResetsTheCounter()
    {
        var admin = NewAdmin();

        Fail(admin, AdminUser.MaxFailedLoginAttempts);

        Assert.Equal(Now.AddMinutes(15), admin.LockedUntil);
        Assert.Equal(AdminUser.LockoutDuration, TimeSpan.FromMinutes(15));
        Assert.Equal(0, admin.FailedLoginCount);
        Assert.True(admin.IsLockedAt(Now));
    }

    [Fact]
    public void IsLockedAt_IsTrueDuringTheLockAndFalseOnceItHasPassed()
    {
        var admin = LockedAdmin();

        Assert.True(admin.IsLockedAt(Now));
        Assert.True(admin.IsLockedAt(Now.AddMinutes(14).AddSeconds(59)));
        Assert.False(admin.IsLockedAt(Now.AddMinutes(15)));
        Assert.False(admin.IsLockedAt(Now.AddHours(1)));
    }

    [Fact]
    public void RegisterSuccessfulLogin_ClearsTheLockAndTheCounter_AndStampsLastLogin()
    {
        var admin = LockedAdmin();
        var later = Now.AddMinutes(20);

        admin.RegisterSuccessfulLogin(later);

        Assert.Null(admin.LockedUntil);
        Assert.Equal(0, admin.FailedLoginCount);
        Assert.Equal(later, admin.LastLoginAt);
        Assert.False(admin.IsLockedAt(later));
    }

    [Fact]
    public void RegisterSuccessfulLogin_AfterSomeFailures_StartsTheCountAgainFromZero()
    {
        var admin = NewAdmin();
        Fail(admin, 3);

        admin.RegisterSuccessfulLogin(Now);
        Fail(admin, 1);

        Assert.Equal(1, admin.FailedLoginCount);
        Assert.False(admin.IsLockedAt(Now));
    }

    private static AdminUser NewAdmin() => AdminUser.Create("admin@example.com", "hash");

    private static AdminUser LockedAdmin()
    {
        var admin = NewAdmin();
        Fail(admin, AdminUser.MaxFailedLoginAttempts);
        return admin;
    }

    private static void Fail(AdminUser admin, int times)
    {
        for (var attempt = 0; attempt < times; attempt++)
        {
            admin.RegisterFailedLogin(Now);
        }
    }
}
