using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Packages;
using RacheliOstPhoto.Application.Packages.Queries;

namespace RacheliOstPhoto.Api.Endpoints;

public static class PackageEndpoints
{
    public static RouteGroupBuilder MapPackageEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/packages").WithTags("Packages");

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetActivePackagesQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("GetPackages")
            .WithSummary("Active packages with their features, in display order.")
            .Produces<IReadOnlyList<PackageDto>>();

        return api;
    }
}
