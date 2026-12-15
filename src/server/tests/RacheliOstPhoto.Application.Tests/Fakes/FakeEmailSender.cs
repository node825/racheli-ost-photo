using RacheliOstPhoto.Application.Common.Interfaces;

namespace RacheliOstPhoto.Application.Tests.Fakes;

/// <summary>Collects every message a handler tried to send instead of delivering it.</summary>
internal sealed class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Sent.Add(message);
        return Task.CompletedTask;
    }
}
