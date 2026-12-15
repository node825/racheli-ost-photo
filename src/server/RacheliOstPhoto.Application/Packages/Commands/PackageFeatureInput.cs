using FluentValidation;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Application.Packages.Commands;

/// <summary>One feature line as sent by the admin editor.</summary>
public sealed record PackageFeatureInput(string TextHe, string TextEn);

internal sealed class PackageFeatureInputsValidator : AbstractValidator<IReadOnlyList<PackageFeatureInput>>
{
    public const int MaxFeatures = 12;

    public PackageFeatureInputsValidator()
    {
        RuleFor(features => features)
            .NotNull().WithErrorCode("validation.required")
            .Must(features => features.Count <= MaxFeatures).WithErrorCode("validation.too_many");

        RuleForEach(features => features).ChildRules(feature =>
        {
            feature.RuleFor(x => x.TextHe).NotEmpty().WithErrorCode("validation.required").MaximumLength(PackageFeature.TextMaxLength).WithErrorCode("validation.too_long");
            feature.RuleFor(x => x.TextEn).NotEmpty().WithErrorCode("validation.required").MaximumLength(PackageFeature.TextMaxLength).WithErrorCode("validation.too_long");
        });
    }
}

/// <summary>Rules shared by create and update: price, duration and included photos mirror the entity's own checks.</summary>
internal static class PackageRules
{
    public static void ApplyCommonRules<T>(
        this AbstractValidator<T> validator,
        Func<T, string> nameHe,
        Func<T, string> nameEn,
        Func<T, string> descriptionHe,
        Func<T, string> descriptionEn,
        Func<T, decimal> priceIls,
        Func<T, int> durationMinutes,
        Func<T, int> includedPhotos,
        Func<T, IReadOnlyList<PackageFeatureInput>> features)
    {
        validator.RuleFor(command => nameHe(command)).NotEmpty().WithErrorCode("validation.required").MaximumLength(Package.NameMaxLength).WithErrorCode("validation.too_long").OverridePropertyName("nameHe");
        validator.RuleFor(command => nameEn(command)).NotEmpty().WithErrorCode("validation.required").MaximumLength(Package.NameMaxLength).WithErrorCode("validation.too_long").OverridePropertyName("nameEn");
        validator.RuleFor(command => descriptionHe(command)).MaximumLength(Package.DescriptionMaxLength).WithErrorCode("validation.too_long").OverridePropertyName("descriptionHe");
        validator.RuleFor(command => descriptionEn(command)).MaximumLength(Package.DescriptionMaxLength).WithErrorCode("validation.too_long").OverridePropertyName("descriptionEn");
        validator.RuleFor(command => priceIls(command)).GreaterThan(0).WithErrorCode("package.price.not_positive").OverridePropertyName("priceIls");
        validator.RuleFor(command => durationMinutes(command)).GreaterThanOrEqualTo(Package.MinDurationMinutes).WithErrorCode("package.duration.too_short").OverridePropertyName("durationMinutes");
        validator.RuleFor(command => includedPhotos(command)).GreaterThanOrEqualTo(1).WithErrorCode("package.included_photos.too_few").OverridePropertyName("includedPhotos");
        // NotNull sits on the parent rule on purpose: FluentValidation skips a child validator when the value is
        // null, so the child's own NotNull would never run and the handler would dereference a missing list.
        validator.RuleFor(command => features(command))
            .NotNull().WithErrorCode("validation.required")
            .SetValidator(new PackageFeatureInputsValidator())
            .OverridePropertyName("features");
    }
}
