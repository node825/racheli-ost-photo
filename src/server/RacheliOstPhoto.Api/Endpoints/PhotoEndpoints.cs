using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Http;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Application.Photos;
using RacheliOstPhoto.Application.Photos.Queries;

namespace RacheliOstPhoto.Api.Endpoints;

public static class PhotoEndpoints
{
    public static RouteGroupBuilder MapPhotoEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/photos").WithTags("Photos");

        group.MapGet("/", async ([AsParameters] PagingParams paging, string? category, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetPublishedPhotosQuery(category, paging.ToPaging(), http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("GetPhotos")
            .WithSummary("Published photos, optionally filtered by category slug, paged (max 100 per page).")
            .Produces<PagedResult<PhotoDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        group.MapGet("/featured", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetFeaturedPhotosQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("GetFeaturedPhotos")
            .WithSummary("Published, featured photos for the home page hero.")
            .Produces<IReadOnlyList<PhotoDto>>();

        group.MapGet("/{id:guid}", async (Guid id, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetPublishedPhotoQuery(id, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("GetPhotoById")
            .WithSummary("One published photo.")
            .Produces<PhotoDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return api;
    }
}
