using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Common.Behaviors;

/// <summary>
/// Runs every <see cref="IValidator{T}"/> registered for the request before the handler. On failure it short-circuits
/// with a <see cref="ValidationError"/> whose field errors are i18n keys, grouped by camelCase field name.
/// </summary>
internal sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators,
    ILogger<ValidationBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, PipelineNext<TResponse> next, CancellationToken cancellationToken)
    {
        var failures = new List<ValidationFailure>();

        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0)
        {
            return await next();
        }

        var fieldErrors = failures
            .GroupBy(failure => ToFieldName(failure.PropertyName), StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(ErrorCodeOf).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);

        // Field names and codes only; the submitted values never reach the log.
        logger.LogWarning(
            "{Request} rejected by validation: {FieldCodes}",
            typeof(TRequest).Name,
            string.Join(", ", fieldErrors.Select(pair => pair.Key + "=" + string.Join("|", pair.Value))));

        return FailureResults.Create<TResponse>(new ValidationError(fieldErrors));
    }

    /// <summary>Uses the rule's explicit error code when one was set, otherwise a generic key per rule type.</summary>
    private static string ErrorCodeOf(ValidationFailure failure) =>
        failure.ErrorCode switch
        {
            null or "" => "validation.invalid",
            "NotEmptyValidator" or "NotNullValidator" => "validation.required",
            "MaximumLengthValidator" or "LengthValidator" => "validation.too_long",
            "MinimumLengthValidator" => "validation.too_short",
            "EmailValidator" => "validation.email",
            "RegularExpressionValidator" => "validation.format",
            "GreaterThanOrEqualValidator" or "GreaterThanValidator" or "InclusiveBetweenValidator"
                or "LessThanOrEqualValidator" or "LessThanValidator" => "validation.out_of_range",
            "EnumValidator" => "validation.invalid_option",
            var explicitCode when explicitCode.Contains('.', StringComparison.Ordinal) => explicitCode,
            _ => "validation.invalid",
        };

    /// <summary><c>Features[0].TextHe</c> becomes <c>features[0].textHe</c>, matching the JSON the client sent.</summary>
    private static string ToFieldName(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
