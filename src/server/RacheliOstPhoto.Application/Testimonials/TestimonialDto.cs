using RacheliOstPhoto.Application.Common.Localization;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Application.Testimonials;

public sealed record TestimonialDto(
    Guid Id,
    string AuthorName,
    string Text,
    string TextHe,
    string TextEn,
    Guid? PhotoId,
    bool IsPublished,
    int SortOrder);

internal static class TestimonialMappings
{
    public static TestimonialDto ToDto(this Testimonial testimonial, Language language) =>
        new(
            testimonial.Id,
            testimonial.AuthorName,
            language.Pick(testimonial.TextHe, testimonial.TextEn),
            testimonial.TextHe,
            testimonial.TextEn,
            testimonial.PhotoId,
            testimonial.IsPublished,
            testimonial.SortOrder);
}
