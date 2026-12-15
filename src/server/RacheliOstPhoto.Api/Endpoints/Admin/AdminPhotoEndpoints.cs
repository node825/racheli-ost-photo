using Microsoft.AspNetCore.Mvc;
using RacheliOstPhoto.Api.Errors;
using RacheliOstPhoto.Api.Http;
using RacheliOstPhoto.Api.Localization;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Application.Photos;
using RacheliOstPhoto.Application.Photos.Commands;
using RacheliOstPhoto.Application.Photos.Queries;

namespace RacheliOstPhoto.Api.Endpoints.Admin;

/// <summary>
/// <c>/admin/photos</c>: the admin grid (every photo, published or not), multipart upload, editing, reordering,
/// publishing and deletion. The upload is the only non-JSON request in the API; see the notes on its limits below.
/// </summary>
public static class AdminPhotoEndpoints
{
    public static RouteGroupBuilder MapAdminPhotoEndpoints(this RouteGroupBuilder admin)
    {
        // The parent group requires the admin policy; documenting the 401 once here covers every endpoint of the group.
        var group = admin.MapGroup("/photos").WithTags("Admin: Photos").ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", async ([AsParameters] PagingParams paging, string? category, PhotoStatusFilter? status, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(
                    new GetAdminPhotosQuery(category, status ?? PhotoStatusFilter.All, paging.ToPaging(), paging.ToSort(), http.ResolveLanguage()),
                    cancellationToken)).ToHttpResult(http))
            .WithName("AdminGetPhotos")
            .WithSummary("Every photo, published or not, filtered by category slug and status (All, Published, Unpublished), paged and sortable (sortOrder, createdAt, takenAt).")
            .Produces<PagedResult<PhotoDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        // Two transport limits, both attached as endpoint metadata so nothing else in the API changes:
        //  - RequestSizeLimitAttribute implements IRequestSizeLimitMetadata. EndpointRoutingMiddleware reads it from the
        //    matched endpoint and raises Kestrel's MaxRequestBodySize (default about 30 MB) before the body is read;
        //    a larger body is cut off with 413.
        //  - WithFormOptions adds IFormOptionsMetadata. The request delegate applies it when it parses the form, so the
        //    multipart body limit (default 128 MB) is raised as well.
        // The command still enforces 20 MB per file and 10 files; these two only make such a request physically possible.
        // DisableAntiforgery: the API is bearer-token only, so the form has no antiforgery cookie to validate.
        group.MapPost("/", async ([FromForm] Guid categoryId, IFormFileCollection files, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(
                    new UploadPhotosCommand(categoryId, files.Select(ToUploadedFile).ToList(), http.ResolveLanguage()),
                    cancellationToken)).ToCreatedResult(http))
            .WithName("AdminUploadPhotos")
            .WithSummary("Uploads 1 to 10 JPEG, PNG or WebP files (20 MB each) into a category as multipart/form-data fields categoryId and files. Each becomes an unpublished photo stored as three WebP variants; the original is discarded.")
            .Produces<IReadOnlyList<PhotoDto>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .DisableAntiforgery()
            .WithFormOptions(multipartBodyLengthLimit: UploadRequestLimits.MaxRequestBodyBytes)
            .WithMetadata(new RequestSizeLimitAttribute(UploadRequestLimits.MaxRequestBodyBytes));

        group.MapPut("/{id:guid}", async (Guid id, UpdatePhotoRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(
                    new UpdatePhotoCommand(id, request.AltHe, request.AltEn, request.CategoryId, request.TakenAt, request.IsFeatured, http.ResolveLanguage()),
                    cancellationToken)).ToHttpResult(http))
            .WithName("AdminUpdatePhoto")
            .WithSummary("Edits alt texts, category, capture date and the featured flag of one photo.")
            .Accepts<UpdatePhotoRequest>("application/json")
            .Produces<PhotoDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/reorder", async (IReadOnlyList<SortOrderItem> items, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ReorderPhotosCommand(items), cancellationToken)).ToNoContentResult(http))
            .WithName("AdminReorderPhotos")
            .WithSummary("Sets the sort order of several photos at once after a drag-and-drop: [{ id, sortOrder }].")
            .Accepts<IReadOnlyList<SortOrderItem>>("application/json")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}/published", async (Guid id, SetPhotoPublishedRequest request, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new SetPhotoPublishedCommand(id, request.IsPublished, http.ResolveLanguage()), cancellationToken)).ToHttpResult(http))
            .WithName("AdminSetPhotoPublished")
            .WithSummary("Publishes or hides one photo. Publishing needs an active category; hiding also removes the photo from the home page hero.")
            .Accepts<SetPhotoPublishedRequest>("application/json")
            .Produces<PhotoDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}", async (Guid id, HttpContext http, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new DeletePhotoCommand(id), cancellationToken)).ToNoContentResult(http))
            .WithName("AdminDeletePhoto")
            .WithSummary("Removes the photo row and its three WebP variants; hero and cover references are cleared first.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return admin;
    }

    /// <summary>
    /// The command is framework-free, so a form file is handed over as its metadata plus a stream factory.
    /// <see cref="IFormFile.OpenReadStream"/> returns a fresh stream on every call, which the handler relies on:
    /// it reads each file twice, once for the signature check and once to decode it.
    /// </summary>
    private static UploadedFile ToUploadedFile(IFormFile file) =>
        new(file.FileName, file.ContentType, file.Length, file.OpenReadStream);
}

/// <summary>The editable fields of a photo; the endpoint adds the route id and the language to form <see cref="UpdatePhotoCommand"/>.</summary>
public sealed record UpdatePhotoRequest(string AltHe, string AltEn, Guid CategoryId, DateOnly? TakenAt, bool IsFeatured);

/// <summary>Body of <c>PATCH /admin/photos/{id}/published</c>.</summary>
public sealed record SetPhotoPublishedRequest(bool IsPublished);
