using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Categories;
using RacheliOstPhoto.Application.Categories.Commands;
using RacheliOstPhoto.Application.Categories.Queries;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;

namespace RacheliOstPhoto.Api.Endpoints.Admin;

/// <summary><c>/admin/categories</c>: the full catalog (active or not, listed or not), create, edit, reorder, toggle and delete.</summary>
public static class AdminCategoryEndpoints
{
    public static RouteGroupBuilder MapAdminCategoryEndpoints(this RouteGroupBuilder admin)
    {
        // The parent group requires the admin policy; documenting the 401 once here covers every endpoint of the group.
        var group = admin.MapGroup("/categories").WithTags("Admin: Categories").ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", async (HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetAllCategoriesQuery(http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminGetCategories")
            .WithSummary("Every category, active or not, listed or not, with cover photo and photo counts.")
            .Produces<IReadOnlyList<CategoryDto>>();

        group.MapPost("/", async (CreateCategoryRequest request, HttpContext http, ISender sender, LinkGenerator links, CancellationToken cancellationToken) =>
            {
                var created = await sender.Send(
                    new CreateCategoryCommand(
                        request.Slug,
                        request.NameHe,
                        request.NameEn,
                        request.DescriptionHe,
                        request.DescriptionEn,
                        request.IsActive,
                        request.IsListed,
                        http.ResolveLanguage()),
                    cancellationToken);

                // Location is the public address of the new category; it answers as soon as the category is active.
                var location = created.IsSuccess
                    ? links.GetPathByName(http, CategoryEndpoints.GetBySlugEndpointName, new { slug = created.Value.Slug })
                    : null;

                return created.ToCreatedResult(http, location);
            })
            .WithName("AdminCreateCategory")
            .WithSummary("Creates a category at the end of the order. The slug is permanent; 409 when another category already uses it.")
            .Accepts<CreateCategoryRequest>("application/json")
            .Produces<CategoryDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (Guid id, UpdateCategoryRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(
                    new UpdateCategoryCommand(
                        id,
                        request.NameHe,
                        request.NameEn,
                        request.DescriptionHe,
                        request.DescriptionEn,
                        request.IsListed,
                        request.CoverPhotoId,
                        http.ResolveLanguage()),
                    cancellationToken)).ToHttpResult(http))
            .WithName("AdminUpdateCategory")
            .WithSummary("Edits texts, listing and cover photo (which must belong to the category). The slug cannot change.")
            .Accepts<UpdateCategoryRequest>("application/json")
            .Produces<CategoryDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", async (Guid id, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new DeleteCategoryCommand(id), cancellationToken)).ToNoContentResult(http))
            .WithName("AdminDeleteCategory")
            .WithSummary("Deletes an empty category. 409 category.has_photos while photos still belong to it; deactivate instead.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/reorder", async (IReadOnlyList<SortOrderItem> items, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ReorderCategoriesCommand(items), cancellationToken)).ToNoContentResult(http))
            .WithName("AdminReorderCategories")
            .WithSummary("Sets the sort order of several categories at once: [{ id, sortOrder }].")
            .Accepts<IReadOnlyList<SortOrderItem>>("application/json")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}/active", async (Guid id, SetCategoryActiveRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new SetCategoryActiveCommand(id, request.IsActive, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminSetCategoryActive")
            .WithSummary("Activates or deactivates a category. An inactive category and its photos leave the public site.")
            .Accepts<SetCategoryActiveRequest>("application/json")
            .Produces<CategoryDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return admin;
    }
}

/// <summary>Body of <c>POST /admin/categories</c>; the endpoint adds the language to form <see cref="CreateCategoryCommand"/>.</summary>
public sealed record CreateCategoryRequest(
    string Slug,
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    bool IsActive,
    bool IsListed);

/// <summary>Body of <c>PUT /admin/categories/{id}</c>; the endpoint adds the route id and the language.</summary>
public sealed record UpdateCategoryRequest(
    string NameHe,
    string NameEn,
    string DescriptionHe,
    string DescriptionEn,
    bool IsListed,
    Guid? CoverPhotoId);

/// <summary>Body of <c>PATCH /admin/categories/{id}/active</c>.</summary>
public sealed record SetCategoryActiveRequest(bool IsActive);
