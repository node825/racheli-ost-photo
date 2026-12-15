using RacheliOstPhoto.Application.Common.Validation;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>The two shared patterns; the client's Zod schemas mirror them, so every case here is a case there too.</summary>
public sealed class PatternsTests
{
    [Theory]
    [InlineData("0501234567")]
    [InlineData("050-1234567")]
    [InlineData("0521234567")]
    [InlineData("0591234567")]
    [InlineData("021234567")]
    [InlineData("02-1234567")]
    [InlineData("031234567")]
    [InlineData("041234567")]
    [InlineData("081234567")]
    [InlineData("091234567")]
    public void IsraeliPhone_AcceptsMobileAndLandlineNumbers(string phone) =>
        Assert.Matches(Patterns.IsraeliPhoneRegex(), phone);

    [Theory]
    [InlineData("")]
    [InlineData("050123456")]
    [InlineData("05012345678")]
    [InlineData("0612345678")]
    [InlineData("0712345678")]
    [InlineData("011234567")]
    [InlineData("0212345678")]
    [InlineData("+972501234567")]
    [InlineData("972501234567")]
    [InlineData("050 1234567")]
    [InlineData("05-01234567")]
    [InlineData("050-123-4567")]
    [InlineData("0501234567a")]
    [InlineData("phone")]
    public void IsraeliPhone_RejectsEverythingElse(string phone) =>
        Assert.DoesNotMatch(Patterns.IsraeliPhoneRegex(), phone);

    [Theory]
    [InlineData("972534199158")]
    [InlineData("1234567890")]
    [InlineData("123456789012345")]
    public void InternationalDigits_AcceptsTenToFifteenDigits(string number) =>
        Assert.Matches(Patterns.InternationalDigitsRegex(), number);

    [Theory]
    [InlineData("")]
    [InlineData("123456789")]
    [InlineData("1234567890123456")]
    [InlineData("+972534199158")]
    [InlineData("972-534199158")]
    public void InternationalDigits_RejectsSignsSeparatorsAndWrongLengths(string number) =>
        Assert.DoesNotMatch(Patterns.InternationalDigitsRegex(), number);
}
