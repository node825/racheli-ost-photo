using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Categories;
using RacheliOstPhoto.Application.Categories.Queries;
using RacheliOstPhoto.Application.Common.Dispatcher;

namespace RacheliOstPhoto.Api.Endpoints;

public static class CategoryEndpoints
{
    /// <summary>Endpoint name of <c>GET /categories/{slug}</c>; the admin create endpoint builds its Location header from it.</summary>
    public const string GetBySlugEndpointName = "GetCategoryBySlug";

    public static RouteGroupBuilder MapCategoryEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/categories").WithTags("Categories");

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetActiveCategoriesQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("GetCategories")
            .WithSummary("Active, listed categories with cover photo and published photo count.")
            .Produces<IReadOnlyList<CategoryDto>>();

        group.MapGet("/{slug}", async (string slug, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetCategoryBySlugQuery(slug, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName(GetBySlugEndpointName)
            .WithSummary("One active category by slug, listed or not.")
            .Produces<CategoryDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        return api;
    }
}
