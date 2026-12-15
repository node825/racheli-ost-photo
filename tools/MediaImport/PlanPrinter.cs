using System.Globalization;

namespace RacheliOstPhoto.MediaImport;

/// <summary>Renders an <see cref="ImportPlan"/> for <c>--dry-run</c>: one line per file, then the skipped ones.</summary>
public static class PlanPrinter
{
    public static void Print(ImportPlan plan, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(output);

        output.WriteLine($"Dry run: {plan.SourceFolder}");
        output.WriteLine(Invariant($"{plan.Files.Count} file(s) would be imported, {plan.Skipped.Count} skipped, {plan.IgnoredCount} ignored (not an image extension). Nothing was written."));
        output.WriteLine();

        if (plan.Files.Count > 0)
        {
            output.WriteLine($"{"File",-40} {"Slug",-16} {"Kept name",-30} Sort order");

            foreach (var file in plan.Files)
            {
                var sortOrder = file.SortOrder is { } order ? order.ToString(CultureInfo.InvariantCulture) : "next in category";
                output.WriteLine($"{file.FileName,-40} {file.Slug,-16} {file.KeptFileName ?? "discarded",-30} {sortOrder}");
            }
        }

        if (plan.Skipped.Count > 0)
        {
            output.WriteLine();
            output.WriteLine("Skipped:");

            foreach (var skipped in plan.Skipped)
            {
                output.WriteLine($"  {skipped.FileName}: {skipped.Reason}");
            }
        }
    }

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}
