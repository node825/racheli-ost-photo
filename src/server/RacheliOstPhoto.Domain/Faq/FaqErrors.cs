using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Faq;

public static class FaqErrors
{
    public static readonly Error NotFound =
        Error.NotFound("faq.not_found", "The FAQ item was not found.");
}
