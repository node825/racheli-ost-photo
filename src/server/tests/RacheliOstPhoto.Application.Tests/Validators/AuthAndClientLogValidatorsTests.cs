using RacheliOstPhoto.Application.Auth.Commands;
using RacheliOstPhoto.Application.ClientLogs.Commands;
using RacheliOstPhoto.Domain.Admin;
using RacheliOstPhoto.Domain.ClientLogs;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>Login shape checks (never whether the credentials are right) and the browser log endpoint limits.</summary>
public sealed class LoginValidatorTests
{
    private readonly LoginValidator _validator = new();

    [Fact]
    public void ValidCredentialsShape_Passes() =>
        ValidatorAssert.Passes(_validator, new LoginCommand("admin@example.com", "secret"));

    [Fact]
    public void EmptyEmail_IsRequired() =>
        ValidatorAssert.Fails(_validator, new LoginCommand(string.Empty, "secret"), "Email", "auth.email.required");

    [Fact]
    public void EmailWithoutAnAtSign_IsInvalid() =>
        ValidatorAssert.Fails(_validator, new LoginCommand("admin.example.com", "secret"), "Email", "auth.email.invalid");

    [Fact]
    public void EmailAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_validator, new LoginCommand("a@" + new string('b', AdminUser.EmailMaxLength - 2), "secret"));

    [Fact]
    public void EmailOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, new LoginCommand("a@" + new string('b', AdminUser.EmailMaxLength - 1), "secret"), "Email", "auth.email.too_long");

    [Fact]
    public void EmptyPassword_IsRequired() =>
        ValidatorAssert.Fails(_validator, new LoginCommand("admin@example.com", string.Empty), "Password", "auth.password.required");

    [Fact]
    public void ToString_HidesThePassword()
    {
        var text = new LoginCommand("admin@example.com", "secret").ToString();

        Assert.DoesNotContain("secret", text, StringComparison.Ordinal);
        Assert.Contains("admin@example.com", text, StringComparison.Ordinal);
    }
}

public sealed class RecordClientLogValidatorTests
{
    private readonly RecordClientLogValidator _validator = new();

    [Fact]
    public void MinimalEntry_Passes() =>
        ValidatorAssert.Passes(_validator, Command());

    [Theory]
    [InlineData(ClientLogLevel.Info)]
    [InlineData(ClientLogLevel.Warning)]
    [InlineData(ClientLogLevel.Error)]
    public void EveryLevel_Passes(ClientLogLevel level) =>
        ValidatorAssert.Passes(_validator, Command(level: level));

    [Fact]
    public void UnknownLevel_IsAnInvalidOption() =>
        ValidatorAssert.Fails(_validator, Command(level: (ClientLogLevel)42), "Level", "validation.invalid_option");

    [Fact]
    public void EmptyMessage_IsRequired() =>
        ValidatorAssert.Fails(_validator, Command(message: " "), "Message", "validation.required");

    [Fact]
    public void MessageAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_validator, Command(message: new string('m', ClientLogEntry.MessageMaxLength)));

    [Fact]
    public void MessageOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command(message: new string('m', ClientLogEntry.MessageMaxLength + 1)), "Message", "validation.too_long");

    [Fact]
    public void UrlOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command(url: "https://" + new string('u', ClientLogEntry.UrlMaxLength)), "Url", "validation.too_long");

    [Fact]
    public void UserAgentOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command(userAgent: new string('u', ClientLogEntry.UserAgentMaxLength + 1)), "UserAgent", "validation.too_long");

    [Fact]
    public void CorrelationIdAtTheLimit_Passes() =>
        ValidatorAssert.Passes(_validator, Command(correlationId: new string('c', ClientLogEntry.CorrelationIdMaxLength)));

    [Fact]
    public void CorrelationIdOneOverTheLimit_IsTooLong() =>
        ValidatorAssert.Fails(_validator, Command(correlationId: new string('c', ClientLogEntry.CorrelationIdMaxLength + 1)), "CorrelationId", "validation.too_long");

    private static RecordClientLogCommand Command(
        ClientLogLevel level = ClientLogLevel.Error,
        string message = "Something broke",
        string? url = null,
        string? userAgent = null,
        string? correlationId = null) =>
        new(level, message, url, userAgent, correlationId, OccurredAt: null);
}
