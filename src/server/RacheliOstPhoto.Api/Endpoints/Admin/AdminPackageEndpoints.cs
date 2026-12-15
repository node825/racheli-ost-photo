using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Application.Packages;
using RacheliOstPhoto.Application.Packages.Commands;
using RacheliOstPhoto.Application.Packages.Queries;

namespace RacheliOstPhoto.Api.Endpoints.Admin;

/// <summary><c>/admin/packages</c>: every package (active or not), create, edit with features, reorder and toggle. Packages are never deleted.</summary>
public static class AdminPackageEndpoints
{
    public static RouteGroupBuilder MapAdminPackageEndpoints(this RouteGroupBuilder admin)
    {
        // The parent group requires the admin policy; documenting the 401 once here covers every endpoint of the group.
        var group = admin.MapGroup("/packages").WithTags("Admin: Packages").ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetAllPackagesQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminGetPackages")
            .WithSummary("Every package with its features, active or not, in display order.")
            .Produces<IReadOnlyList<PackageDto>>();

        group.MapPost("/", async (CreatePackageRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(
                    new CreatePackageCommand(
                        request.Slug,
                        request.NameHe,
                        request.NameEn,
                        request.DescriptionHe,
                        request.DescriptionEn,
                        request.PriceIls,
                        request.DurationMinutes,
                        request.IncludedPhotos,
                        request.IsHighlighted,
                        request.Features,
                        http.ResolveLanguage()),
                    cancellationToken)).ToCreatedResult(http))
            .WithName("AdminCreatePackage")
            .WithSummary("Creates an active package with its features at the end of the order. The slug is permanent; 409 when taken.")
            .Accepts<CreatePackageRequest>("application/json")
            .Produces<PackageDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (Guid id, UpdatePackageRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(
                    new UpdatePackageCommand(
                        id,
                        request.NameHe,
                        request.NameEn,
                        request.DescriptionHe,
                        request.DescriptionEn,
                        request.PriceIls,
                        request.DurationMinutes,
                        request.IncludedPhotos,
                        request.IsHighlighted,
                        request.Features,
                        http.ResolveLanguage()),
                    cancellationToken)).ToHttpResult(http))
            .WithName("AdminUpdatePackage")
            .WithSummary("Edits a package and replaces its whole feature list. The slug and the sample flag cannot change.")
            .Accepts<UpdatePackageRequest>("application/json")
            .Produces<PackageDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}/active", async (Guid id, SetPackageActiveRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new SetPackageActiveCommand(id, request.IsActive, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminSetPackageActive")
            .WithSummary("Shows or hides a package on the public site.")
            .Accepts<SetPackageActiveRequest>("application/json")
            .Produces<PackageDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/reorder", async (IReadOnlyList<SortOrderItem> items, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ReorderPackagesCommand(items), cancellationToken)).ToNoContentResult(http))
            .WithName("AdminReorderPackages")
            .WithSummary("Sets the sort order of several packages at once: [{ id, sortOrder }].")
            .Accepts<IReadOnlyList<SortOrderItem>>("application/json")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return admin;
    }
}

/// <summary>Body of <c>POST /admin/packages</c>; the endpoint adds the language to form <see cref="CreatePackageCommand"/>.</summary>
public sealed record CreatePackageRequest(
    string Slug,
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    decimal PriceIls,
    int DurationMinutes,
    int IncludedPhotos,
    bool IsHighlighted,
    IReadOnlyList<PackageFeatureInput> Features);

/// <summary>Body of <c>PUT /admin/packages/{id}</c>; the endpoint adds the route id and the language.</summary>
public sealed record UpdatePackageRequest(
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    decimal PriceIls,
    int DurationMinutes,
    int IncludedPhotos,
    bool IsHighlighted,
    IReadOnlyList<PackageFeatureInput> Features);

/// <summary>Body of <c>PATCH /admin/packages/{id}/active</c>.</summary>
public sealed record SetPackageActiveRequest(bool IsActive);
