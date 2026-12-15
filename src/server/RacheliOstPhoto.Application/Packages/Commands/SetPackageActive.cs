using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Application.Packages.Commands;

public sealed record SetPackageActiveCommand(Guid Id, bool IsActive, Language Language) : IRequest<Result<PackageDto>>;

internal sealed class SetPackageActiveValidator : AbstractValidator<SetPackageActiveCommand>
{
    public SetPackageActiveValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
    }
}

internal sealed class SetPackageActiveHandler(IPackageRepository packages, IUnitOfWork unitOfWork)
    : IRequestHandler<SetPackageActiveCommand, Result<PackageDto>>
{
    public async Task<Result<PackageDto>> Handle(SetPackageActiveCommand request, CancellationToken cancellationToken)
    {
        var package = await packages.GetWithFeaturesAsync(request.Id, cancellationToken);
        if (package is null)
        {
            return Result.Failure<PackageDto>(PackageErrors.NotFound);
        }

        package.SetActive(request.IsActive);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(package.ToDto(request.Language));
    }
}
