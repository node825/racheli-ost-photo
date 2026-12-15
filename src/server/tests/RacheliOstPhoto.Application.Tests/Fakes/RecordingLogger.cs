using Microsoft.Extensions.Logging;

namespace RacheliOstPhoto.Application.Tests.Fakes;

/// <summary>One recorded log call: the short category name, the level and the rendered message.</summary>
internal sealed record LogEntry(string Category, LogLevel Level, string Message);

/// <summary>Shared list that every <see cref="RecordingLogger{T}"/> in a container appends to, in call order.</summary>
internal sealed class LogSink
{
    public List<LogEntry> Entries { get; } = [];
}

/// <summary>Registered as <c>ILogger&lt;T&gt;</c> in tests, so behaviors log into the sink instead of a real provider.</summary>
internal sealed class RecordingLogger<T>(LogSink sink) : ILogger<T>
{
    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull => NoScope.Instance;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        var category = typeof(T).Name;
        var tick = category.IndexOf('`', StringComparison.Ordinal);
        if (tick >= 0)
        {
            category = category[..tick];
        }

        sink.Entries.Add(new LogEntry(category, logLevel, formatter(state, exception)));
    }

    private sealed class NoScope : IDisposable
    {
        public static readonly NoScope Instance = new();

        public void Dispose()
        {
        }
    }
}
