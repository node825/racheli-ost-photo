namespace RacheliOstPhoto.Application.Common.Interfaces;

/// <summary>
/// Sends notification emails. v1.0 ships only <c>LoggingEmailSender</c>, which writes a line to the log instead
/// (spec decision 7); a real provider is a backlog item and plugs in here.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public sealed record EmailMessage(string To, string Subject, string Body);
