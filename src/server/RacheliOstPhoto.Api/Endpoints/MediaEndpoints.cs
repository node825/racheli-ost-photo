using Microsoft.Net.Http.Headers;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Media;

namespace RacheliOstPhoto.Api.Endpoints;

/// <summary>
/// <c>GET /media/{variant}/{storageKey}.webp</c>: streams one WebP variant with a one-year immutable cache header
/// and an ETag. Files never change under a key, so aggressive caching is safe. Originals are never here.
/// </summary>
public static class MediaEndpoints
{
    private const string WebpExtension = ".webp";
    private const string CacheControlValue = "public, max-age=31536000, immutable";

    public static IEndpointRouteBuilder MapMediaEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/media/{variant}/{file}", async (string variant, string file, IMediaStorage storage, HttpContext http, CancellationToken cancellationToken) =>
            {
                if (!MediaVariants.TryParse(variant, out var mediaVariant) || !TryParseFileName(file, out var storageKey))
                {
                    return Results.NotFound();
                }

                var media = await storage.OpenReadAsync(mediaVariant, storageKey, cancellationToken);

                if (media is null)
                {
                    return Results.NotFound();
                }

                http.Response.Headers.CacheControl = CacheControlValue;

                return Results.Stream(
                    media.Content,
                    "image/webp",
                    lastModified: media.LastModifiedUtc,
                    entityTag: new EntityTagHeaderValue($"\"{storageKey:N}-{mediaVariant.Name()}\""));
            })
            .WithName("GetMedia")
            .WithTags("Media")
            .ExcludeFromDescription();

        return app;
    }

    private static bool TryParseFileName(string file, out Guid storageKey)
    {
        storageKey = Guid.Empty;

        return file.EndsWith(WebpExtension, StringComparison.OrdinalIgnoreCase)
               && Guid.TryParseExact(file[..^WebpExtension.Length], "D", out storageKey);
    }
}
