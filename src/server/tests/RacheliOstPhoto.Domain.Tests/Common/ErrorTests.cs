using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Domain.BookingRequests;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Tests.Common;

/// <summary>Error factories carry the right <see cref="ErrorType"/>; the two specialised records add their extras.</summary>
public class ErrorTests
{
    private static readonly DateTime Now = new(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void None_HasAnEmptyCodeAndMessage()
    {
        Assert.Equal(string.Empty, Error.None.Code);
        Assert.Equal(string.Empty, Error.None.Message);
    }

    [Theory]
    [InlineData(ErrorType.Validation)]
    [InlineData(ErrorType.NotFound)]
    [InlineData(ErrorType.Conflict)]
    [InlineData(ErrorType.Unauthorized)]
    [InlineData(ErrorType.Forbidden)]
    [InlineData(ErrorType.Locked)]
    [InlineData(ErrorType.Failure)]
    public void FactoryMethod_SetsTheMatchingType(ErrorType type)
    {
        var error = type switch
        {
            ErrorType.Validation => Error.Validation("x.code", "message"),
            ErrorType.NotFound => Error.NotFound("x.code", "message"),
            ErrorType.Conflict => Error.Conflict("x.code", "message"),
            ErrorType.Unauthorized => Error.Unauthorized("x.code", "message"),
            ErrorType.Forbidden => Error.Forbidden("x.code", "message"),
            ErrorType.Locked => Error.Locked("x.code", "message"),
            ErrorType.Failure => Error.Failure("x.code", "message"),
            _ => throw new InvalidOperationException("Unknown error type."),
        };

        Assert.Equal(type, error.Type);
        Assert.Equal("x.code", error.Code);
        Assert.Equal("message", error.Message);
    }

    [Fact]
    public void Errors_AreRecords_SoEqualFieldsMeanEqualErrors()
    {
        var first = Error.NotFound("photo.not_found", "The photo was not found.");
        var second = Error.NotFound("photo.not_found", "The photo was not found.");
        var otherType = Error.Conflict("photo.not_found", "The photo was not found.");

        Assert.Equal(first, second);
        Assert.NotEqual(first, otherType);
        Assert.NotEqual(Error.None, first);
    }

    [Fact]
    public void ValidationError_UsesTheSharedCode_AndCarriesTheFieldErrors()
    {
        var fields = new Dictionary<string, string[]> { ["phone"] = ["booking.phone.invalid"] };

        var error = new ValidationError(fields);

        Assert.Equal("validation.failed", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(["booking.phone.invalid"], error.FieldErrors["phone"]);
        Assert.IsAssignableFrom<Error>(error);
    }

    [Fact]
    public void LockedError_IsALockedTypedError_WithTheLockEndAndRetryAfter()
    {
        var until = Now.AddMinutes(10);

        var error = new LockedError("auth.locked", "Locked.", until, TimeSpan.FromMinutes(10));

        Assert.Equal(ErrorType.Locked, error.Type);
        Assert.Equal(until, error.LockedUntilUtc);
        Assert.Equal(TimeSpan.FromMinutes(10), error.RetryAfter);
        Assert.IsAssignableFrom<Error>(error);
    }

    [Fact]
    public void AdminUserErrors_LockedUntil_RetryAfterIsTheRemainingTime()
    {
        var error = AdminUserErrors.LockedUntil(Now.AddMinutes(7), Now);

        Assert.Equal("auth.locked", error.Code);
        Assert.Equal(TimeSpan.FromMinutes(7), error.RetryAfter);
        Assert.Equal(Now.AddMinutes(7), error.LockedUntilUtc);
    }

    [Fact]
    public void AdminUserErrors_LockedUntil_RetryAfterIsNeverNegative()
    {
        var alreadyOver = AdminUserErrors.LockedUntil(Now.AddMinutes(-1), Now);
        var endingNow = AdminUserErrors.LockedUntil(Now, Now);

        Assert.Equal(TimeSpan.Zero, alreadyOver.RetryAfter);
        Assert.Equal(TimeSpan.Zero, endingNow.RetryAfter);
    }

    [Fact]
    public void BookingRequestErrors_InvalidTransition_NamesBothStatuses()
    {
        var error = BookingRequestErrors.InvalidTransition(BookingStatus.Completed, BookingStatus.New);

        Assert.Equal(ErrorType.Conflict, error.Type);
        Assert.Contains("Completed", error.Message, StringComparison.Ordinal);
        Assert.Contains("New", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Result_SuccessWithAnError_OrFailureWithNone_IsAProgrammingError()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Failure(null!));
        Assert.Throws<InvalidOperationException>(() => Result.Failure(Error.None));
        Assert.Throws<InvalidOperationException>(() => Result.Failure<int>(Error.None));
    }
}
