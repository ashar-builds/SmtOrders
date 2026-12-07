using System.Text;

namespace SmtOrders.Client.Common.Logging;

/// <summary>
/// Reports errors by their type and stack trace only. Log messages, logged values and exception messages are never
/// written, because they can carry addresses, identifiers or what the user typed, and the browser console is open to anyone.
/// Each report is a single line, so that it stays one console entry. Blazor shows its error bar for whatever reaches the
/// error stream, so only fatal errors are written with <paramref name="writeFatal"/>.
/// </summary>
internal sealed class RedactedErrorLoggerProvider(Action<string> write, Action<string> writeFatal) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new RedactedErrorLogger(categoryName, write, writeFatal);

    public void Dispose()
    {
    }

    private sealed class RedactedErrorLogger(string category, Action<string> write, Action<string> writeFatal) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is LogLevel.Error or LogLevel.Critical;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var report = new StringBuilder().Append(logLevel).Append(": ").Append(category).Append('[').Append(eventId.Id).Append(']');

            for (var error = exception; error is not null; error = error.InnerException)
            {
                report.Append(' ').Append(error.GetType().FullName).Append(' ').Append(error.StackTrace);
            }

            var line = report.ToString().ReplaceLineEndings(" ");
            (logLevel == LogLevel.Critical ? writeFatal : write)(line);
        }
    }
}
