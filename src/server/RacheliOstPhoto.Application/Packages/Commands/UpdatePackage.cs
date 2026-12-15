using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Application.Packages.Commands;

/// <summary>Edits a package and replaces its feature list. The slug and the sample flag are immutable.</summary>
public sealed record UpdatePackageCommand(
    Guid Id,
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    decimal PriceIls,
    int DurationMinutes,
    int IncludedPhotos,
    bool IsHighlighted,
    IReadOnlyList<PackageFeatureInput> Features,
    Language Language) : IRequest<Result<PackageDto>>;

internal sealed class UpdatePackageValidator : AbstractValidator<UpdatePackageCommand>
{
    public UpdatePackageValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");

        this.ApplyCommonRules(
            command => command.NameHe,
            command => command.NameEn,
            command => command.DescriptionHe,
            command => command.DescriptionEn,
            command => command.PriceIls,
            command => command.DurationMinutes,
            command => command.IncludedPhotos,
            command => command.Features);
    }
}

internal sealed class UpdatePackageHandler(IPackageRepository packages, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdatePackageCommand, Result<PackageDto>>
{
    public async Task<Result<PackageDto>> Handle(UpdatePackageCommand request, CancellationToken cancellationToken)
    {
        var package = await packages.GetWithFeaturesAsync(request.Id, cancellationToken);
        if (package is null)
        {
            return Result.Failure<PackageDto>(PackageErrors.NotFound);
        }

        var updated = package.Update(
            request.NameHe,
            request.NameEn,
            request.DescriptionHe,
            request.DescriptionEn,
            request.PriceIls,
            request.DurationMinutes,
            request.IncludedPhotos,
            request.IsHighlighted);

        if (updated.IsFailure)
        {
            return Result.Failure<PackageDto>(updated.Error);
        }

        package.ReplaceFeatures(request.Features.Select(feature => new PackageFeatureText(feature.TextHe, feature.TextEn)));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(package.ToDto(request.Language));
    }
}
