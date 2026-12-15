using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Testimonials;

public static class TestimonialErrors
{
    public static readonly Error NotFound =
        Error.NotFound("testimonial.not_found", "The testimonial was not found.");

    public static readonly Error PhotoNotFound =
        Error.Validation("testimonial.photo.not_found", "The linked photo does not exist.");
}
