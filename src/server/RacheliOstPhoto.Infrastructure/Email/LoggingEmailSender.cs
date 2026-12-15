using Microsoft.Extensions.Logging;
using RacheliOstPhoto.Application.Common.Interfaces;

namespace RacheliOstPhoto.Infrastructure.Email;

/// <summary>
/// The v1.0 stand-in for a mail provider (spec decision 7): writes one log line per message instead of sending it.
/// Only the subject is logged; recipient and body stay out of the log.
/// </summary>
internal sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        logger.LogInformation("Email not sent (no provider configured in v1.0): {Subject}", message.Subject);
        return Task.CompletedTask;
    }
}
