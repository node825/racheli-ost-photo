using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace RacheliOstPhoto.Api.Health;

/// <summary><c>GET /health</c> as JSON for tools and <c>GET /health/ui</c> as a small page for humans.</summary>
public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = WriteJsonAsync });
        endpoints.MapGet("/health/ui", RenderPageAsync).ExcludeFromDescription();
        return endpoints;
    }

    private static Task WriteJsonAsync(HttpContext context, HealthReport report)
    {
        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 1),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
                durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 1),
            }),
        };

        return context.Response.WriteAsJsonAsync(payload);
    }

    private static async Task<IResult> RenderPageAsync(HealthCheckService healthCheckService, CancellationToken cancellationToken)
    {
        var report = await healthCheckService.CheckHealthAsync(cancellationToken);
        var encoder = HtmlEncoder.Default;
        var html = new StringBuilder();

        html.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>RacheliOstPhoto health</title>");
        html.Append("<style>body{font-family:system-ui,sans-serif;max-width:640px;margin:48px auto;padding:0 24px;color:#3a3236;background:#fbf7f2}");
        html.Append("h1{font-weight:500}table{border-collapse:collapse;width:100%}td,th{text-align:left;padding:10px 12px;border-bottom:1px solid #eee3e0}");
        html.Append(".Healthy{color:#3f7f9e}.Degraded{color:#d9823f}.Unhealthy{color:#c94c73}</style></head><body>");
        html.Append(CultureInfo.InvariantCulture, $"<h1>Health: <span class=\"{report.Status}\">{report.Status}</span></h1>");
        html.Append("<table><tr><th>Check</th><th>Status</th><th>Details</th><th>Duration</th></tr>");

        foreach (var (name, entry) in report.Entries)
        {
            html.Append(CultureInfo.InvariantCulture, $"<tr><td>{encoder.Encode(name)}</td>");
            html.Append(CultureInfo.InvariantCulture, $"<td class=\"{entry.Status}\">{entry.Status}</td>");
            html.Append(CultureInfo.InvariantCulture, $"<td>{encoder.Encode(entry.Description ?? string.Empty)}</td>");
            html.Append(CultureInfo.InvariantCulture, $"<td>{entry.Duration.TotalMilliseconds:F1} ms</td></tr>");
        }

        html.Append("</table><p><a href=\"/health\">JSON</a></p></body></html>");

        return Results.Content(html.ToString(), "text/html; charset=utf-8");
    }
}
