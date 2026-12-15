using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Common.Localization;

/// <summary>Picks the He or En column for the requested display language.</summary>
public static class LocalizedText
{
    public static string Pick(this Language language, string he, string en) =>
        language == Language.He ? he : en;
}
