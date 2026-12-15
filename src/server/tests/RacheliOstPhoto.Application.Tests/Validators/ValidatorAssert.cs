using FluentValidation;

namespace RacheliOstPhoto.Application.Tests.Validators;

/// <summary>
/// Three readable assertions over a FluentValidation result. Every rule in the project sets an explicit error code,
/// so a test names the property and the exact code it expects, the same pair the client receives.
/// </summary>
internal static class ValidatorAssert
{
    public static void Passes<T>(IValidator<T> validator, T instance)
    {
        var result = validator.Validate(instance);
        Assert.True(result.IsValid, "Expected no errors but got: " + Describe(result));
    }

    public static void Fails<T>(IValidator<T> validator, T instance, string propertyName, string errorCode)
    {
        var result = validator.Validate(instance);
        Assert.True(
            result.Errors.Any(error => error.PropertyName == propertyName && error.ErrorCode == errorCode),
            $"Expected {propertyName}={errorCode} but got: {Describe(result)}");
    }

    public static void PassesFor<T>(IValidator<T> validator, T instance, string propertyName)
    {
        var result = validator.Validate(instance);
        Assert.DoesNotContain(result.Errors, error => error.PropertyName == propertyName);
    }

    private static string Describe(FluentValidation.Results.ValidationResult result) =>
        result.IsValid
            ? "(none)"
            : string.Join(", ", result.Errors.Select(error => error.PropertyName + "=" + error.ErrorCode));
}
