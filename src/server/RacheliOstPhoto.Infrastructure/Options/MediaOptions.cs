using System.ComponentModel.DataAnnotations;

namespace RacheliOstPhoto.Infrastructure.Options;

/// <summary>Section <c>Media</c>: where the three WebP variants of every photo are stored.</summary>
public sealed class MediaOptions
{
    public const string SectionName = "Media";

    /// <summary><c>Local</c> in v1.0. <c>R2</c> (Cloudflare) is a backlog item.</summary>
    [Required]
    public string Provider { get; set; } = "Local";

    /// <summary>Root folder for <c>{variant}/{storageKey}.webp</c>, relative to the working directory when not absolute.</summary>
    [Required]
    public string RootPath { get; set; } = "./media";
}
