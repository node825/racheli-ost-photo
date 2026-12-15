using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RacheliOstPhoto.Application.Common.Behaviors;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Tests.Fakes;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Tests.Common.Dispatcher;

/// <summary>
/// The in-house dispatcher end to end: <see cref="Sender"/> resolves the handler, wraps it in the registered
/// behaviors (logging outside, validation inside) and runs the chain. A tiny <see cref="PingRequest"/> with its own
/// handler and validator stands in for a real command, so the tests depend on nothing in the feature folders.
/// </summary>
public sealed class PipelineTests
{
    [Fact]
    public void AddApplication_RegistersLoggingBeforeValidation()
    {
        using var provider = BuildProvider();

        var behaviors = provider.GetServices<IPipelineBehavior<PingRequest, Result<string>>>()
            .Select(behavior => behavior.GetType().GetGenericTypeDefinition())
            .ToList();

        // Registration order is execution order: the first one is the outermost wrapper.
        Assert.Equal([typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>)], behaviors);
    }

    [Fact]
    public async Task Send_RunsBehaviorsInRegistrationOrder_FirstRegisteredIsOutermost()
    {
        var trace = new Trace();
        var services = new ServiceCollection();
        services.AddScoped<ISender, Sender>();
        services.AddSingleton(trace);
        services.AddScoped<IRequestHandler<PingRequest, Result<string>>, PingHandler>();
        services.AddTransient<IPipelineBehavior<PingRequest, Result<string>>>(_ => new ProbeBehavior("A", trace));
        services.AddTransient<IPipelineBehavior<PingRequest, Result<string>>>(_ => new ProbeBehavior("B", trace));
        services.AddTransient<IPipelineBehavior<PingRequest, Result<string>>>(_ => new ProbeBehavior("C", trace));
        using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<ISender>().Send(new PingRequest("hello"), CancellationToken.None);

        Assert.Equal(["A:before", "B:before", "C:before", "handler", "C:after", "B:after", "A:after"], trace.Steps);
    }

    [Fact]
    public async Task Send_ValidRequest_ReachesTheHandlerAndLogsOneInformationLine()
    {
        using var provider = BuildProvider();
        var trace = provider.GetRequiredService<Trace>();
        var sink = provider.GetRequiredService<LogSink>();

        var result = await Send(provider, new PingRequest("hello"));

        Assert.True(result.IsSuccess);
        Assert.Equal("pong:hello", result.Value);
        Assert.Equal(["handler"], trace.Steps);

        var entry = Assert.Single(sink.Entries);
        Assert.Equal("LoggingBehavior", entry.Category);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.StartsWith("PingRequest handled in", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Send_InvalidRequest_NeverReachesTheHandler()
    {
        using var provider = BuildProvider();
        var trace = provider.GetRequiredService<Trace>();

        var result = await Send(provider, new PingRequest(string.Empty));

        Assert.True(result.IsFailure);
        Assert.Empty(trace.Steps);
    }

    [Fact]
    public async Task Send_InvalidRequest_ReturnsValidationErrorWithFieldNamesAndCodes()
    {
        using var provider = BuildProvider();

        var result = await Send(provider, new PingRequest(string.Empty));

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("validation.failed", error.Code);
        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(["ping.text.required"], error.FieldErrors["text"]);
    }

    [Fact]
    public async Task Send_InvalidRequest_UsesTheGenericCodeWhenTheRuleSetsNone()
    {
        using var provider = BuildProvider();

        var result = await Send(provider, new PingRequest("hello", Tag: "too-long"));

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(["validation.too_long"], error.FieldErrors["tag"]);
        Assert.DoesNotContain("text", error.FieldErrors.Keys);
    }

    [Fact]
    public async Task Send_InvalidRequest_CamelCasesNestedFieldNamesLikeTheClientJson()
    {
        using var provider = BuildProvider();

        var result = await Send(provider, new PingRequest("hello", Tags: [new PingTag("ok"), new PingTag(string.Empty)]));

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(["validation.required"], error.FieldErrors["tags[1].name"]);
    }

    [Fact]
    public async Task Send_InvalidRequest_IsLoggedByValidationFirstAndThenByLogging()
    {
        using var provider = BuildProvider();
        var sink = provider.GetRequiredService<LogSink>();

        await Send(provider, new PingRequest(string.Empty));

        // Validation logs on the way in, logging on the way out: proof that logging wraps validation.
        Assert.Equal(2, sink.Entries.Count);
        Assert.Equal("ValidationBehavior", sink.Entries[0].Category);
        Assert.Equal(LogLevel.Warning, sink.Entries[0].Level);
        Assert.Contains("text=ping.text.required", sink.Entries[0].Message, StringComparison.Ordinal);
        Assert.Equal("LoggingBehavior", sink.Entries[1].Category);
        Assert.Equal(LogLevel.Warning, sink.Entries[1].Level);
        Assert.Contains("validation.failed", sink.Entries[1].Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Send_ReturnsTheHandlerResultInstanceUnchanged()
    {
        using var provider = BuildProvider();
        var trace = provider.GetRequiredService<Trace>();

        var result = await Send(provider, new PingRequest("hello"));

        Assert.Same(trace.HandlerResult, result);
    }

    [Fact]
    public async Task Send_HandlerFailure_PassesThroughAndIsLoggedWithItsCode()
    {
        using var provider = BuildProvider();
        var sink = provider.GetRequiredService<LogSink>();

        var result = await Send(provider, new PingRequest("fail"));

        Assert.True(result.IsFailure);
        Assert.Equal("ping.not_found", result.Error.Code);
        var entry = Assert.Single(sink.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("ping.not_found", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Send_ForwardsTheCancellationTokenToBehaviorsAndHandler()
    {
        var trace = new Trace();
        using var provider = BuildProvider(services =>
        {
            services.AddSingleton(trace);
            services.AddTransient<IPipelineBehavior<PingRequest, Result<string>>>(_ => new ProbeBehavior("probe", trace));
        });
        using var cancellation = new CancellationTokenSource();

        await provider.GetRequiredService<ISender>().Send(new PingRequest("hello"), cancellation.Token);

        Assert.Equal(cancellation.Token, trace.HandlerToken);
        Assert.Equal(cancellation.Token, trace.ProbeToken);
    }

    [Fact]
    public async Task Send_RequestWithoutValidators_StillReachesTheHandler()
    {
        using var provider = BuildProvider(services =>
            services.AddScoped<IRequestHandler<NoRulesRequest, Result>, NoRulesHandler>());

        var result = await provider.GetRequiredService<ISender>().Send(new NoRulesRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void FailureResults_BuildsAFailedResultForBothResultShapes()
    {
        var error = Error.NotFound("x.not_found", "gone");

        var plain = FailureResults.Create<Result>(error);
        var typed = FailureResults.Create<Result<int>>(error);

        Assert.True(plain.IsFailure);
        Assert.Same(error, plain.Error);
        Assert.True(typed.IsFailure);
        Assert.Same(error, typed.Error);
    }

    [Fact]
    public void FailureResults_RefusesAResponseTypeThatIsNotAResult() =>
        Assert.Throws<InvalidOperationException>(() => FailureResults.Create<string>(Error.Failure("x", "y")));

    private static ServiceProvider BuildProvider(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton<LogSink>();
        services.AddSingleton(typeof(ILogger<>), typeof(RecordingLogger<>));
        services.AddSingleton<Trace>();
        services.AddScoped<IRequestHandler<PingRequest, Result<string>>, PingHandler>();
        services.AddScoped<IValidator<PingRequest>, PingValidator>();
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private static Task<Result<string>> Send(ServiceProvider provider, PingRequest request) =>
        provider.GetRequiredService<ISender>().Send(request, CancellationToken.None);

    /// <summary>What the handler and the probes observed during one send.</summary>
    public sealed class Trace
    {
        public List<string> Steps { get; } = [];

        public Result<string>? HandlerResult { get; set; }

        public CancellationToken? HandlerToken { get; set; }

        public CancellationToken? ProbeToken { get; set; }
    }

    public sealed record PingTag(string Name);

    public sealed record PingRequest(string Text, string Tag = "ok", IReadOnlyList<PingTag>? Tags = null) : IRequest<Result<string>>;

    public sealed record NoRulesRequest : IRequest<Result>;

    private sealed class PingValidator : AbstractValidator<PingRequest>
    {
        public PingValidator()
        {
            RuleFor(request => request.Text).NotEmpty().WithErrorCode("ping.text.required");
            RuleFor(request => request.Tag).MaximumLength(3);
            RuleForEach(request => request.Tags).ChildRules(tag => tag.RuleFor(x => x.Name).NotEmpty());
        }
    }

    private sealed class PingHandler(Trace trace) : IRequestHandler<PingRequest, Result<string>>
    {
        public Task<Result<string>> Handle(PingRequest request, CancellationToken cancellationToken)
        {
            trace.Steps.Add("handler");
            trace.HandlerToken = cancellationToken;
            trace.HandlerResult = request.Text == "fail"
                ? Result.Failure<string>(Error.NotFound("ping.not_found", "No pong for you."))
                : Result.Success("pong:" + request.Text);
            return Task.FromResult(trace.HandlerResult);
        }
    }

    private sealed class NoRulesHandler : IRequestHandler<NoRulesRequest, Result>
    {
        public Task<Result> Handle(NoRulesRequest request, CancellationToken cancellationToken) => Task.FromResult(Result.Success());
    }

    private sealed class ProbeBehavior(string name, Trace trace) : IPipelineBehavior<PingRequest, Result<string>>
    {
        public async Task<Result<string>> Handle(PingRequest request, PipelineNext<Result<string>> next, CancellationToken cancellationToken)
        {
            trace.ProbeToken = cancellationToken;
            trace.Steps.Add(name + ":before");
            var response = await next();
            trace.Steps.Add(name + ":after");
            return response;
        }
    }
}
