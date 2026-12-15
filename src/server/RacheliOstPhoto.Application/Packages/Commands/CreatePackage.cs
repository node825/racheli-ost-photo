using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Application.Packages.Commands;

public sealed record CreatePackageCommand(
    string Slug,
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

internal sealed class CreatePackageValidator : AbstractValidator<CreatePackageCommand>
{
    public CreatePackageValidator()
    {
        RuleFor(command => command.Slug).Must(Slugs.IsValid).WithErrorCode("package.slug.invalid");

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

internal sealed class CreatePackageHandler(IPackageRepository packages, IUnitOfWork unitOfWork)
    : IRequestHandler<CreatePackageCommand, Result<PackageDto>>
{
    public async Task<Result<PackageDto>> Handle(CreatePackageCommand request, CancellationToken cancellationToken)
    {
        if (await packages.SlugExistsAsync(request.Slug, cancellationToken))
        {
            return Result.Failure<PackageDto>(PackageErrors.SlugTaken);
        }

        var existing = await packages.GetAllAsync(cancellationToken);
        var sortOrder = existing.Count == 0 ? 0 : existing.Max(package => package.SortOrder) + 1;

        var created = Package.Create(
            request.Slug,
            request.NameHe,
            request.NameEn,
            request.DescriptionHe,
            request.DescriptionEn,
            request.PriceIls,
            request.DurationMinutes,
            request.IncludedPhotos,
            sortOrder,
            request.IsHighlighted);

        if (created.IsFailure)
        {
            return Result.Failure<PackageDto>(created.Error);
        }

        var package = created.Value;
        package.ReplaceFeatures(request.Features.Select(feature => new PackageFeatureText(feature.TextHe, feature.TextEn)));

        packages.Add(package);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(package.ToDto(request.Language));
    }
}
