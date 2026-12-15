using FluentValidation;
using Microsoft.Extensions.Logging;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.ClientLogs;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.ClientLogs.Commands;

/// <summary>A browser-side failure posted by the client's logger. Stored, and echoed into the server log.</summary>
public sealed record RecordClientLogCommand(
    ClientLogLevel Level,
    string Message,
    string? Url,
    string? UserAgent,
    string? CorrelationId,
    DateTime? OccurredAt) : IRequest<Result>;

internal sealed class RecordClientLogValidator : AbstractValidator<RecordClientLogCommand>
{
    public RecordClientLogValidator()
    {
        RuleFor(command => command.Level).IsInEnum().WithErrorCode("validation.invalid_option");

        RuleFor(command => command.Message)
            .NotEmpty().WithErrorCode("validation.required")
            .MaximumLength(ClientLogEntry.MessageMaxLength).WithErrorCode("validation.too_long");

        RuleFor(command => command.Url).MaximumLength(ClientLogEntry.UrlMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.UserAgent).MaximumLength(ClientLogEntry.UserAgentMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.CorrelationId).MaximumLength(ClientLogEntry.CorrelationIdMaxLength).WithErrorCode("validation.too_long");
    }
}

internal sealed class RecordClientLogHandler(
    IClientLogRepository clientLogs,
    IUnitOfWork unitOfWork,
    IClock clock,
    ILogger<RecordClientLogHandler> logger)
    : IRequestHandler<RecordClientLogCommand, Result>
{
    public async Task<Result> Handle(RecordClientLogCommand request, CancellationToken cancellationToken)
    {
        var occurredAt = request.OccurredAt is { } reported
            ? (reported.Kind == DateTimeKind.Utc ? reported : reported.ToUniversalTime())
            : clock.UtcNow;

        var entry = ClientLogEntry.Create(
            request.Level,
            request.Message,
            request.Url,
            request.UserAgent,
            request.CorrelationId,
            occurredAt);

        clientLogs.Add(entry);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var level = request.Level switch
        {
            ClientLogLevel.Error => LogLevel.Error,
            ClientLogLevel.Warning => LogLevel.Warning,
            _ => LogLevel.Information,
        };

        logger.Log(level, "Client {ClientLevel} at {Url}: {ClientMessage}", request.Level, entry.Url, entry.Message);

        return Result.Success();
    }
}
