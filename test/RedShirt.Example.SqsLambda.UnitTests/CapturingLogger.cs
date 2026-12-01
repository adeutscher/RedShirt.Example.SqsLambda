using Microsoft.Extensions.Logging;

namespace RedShirt.Example.SqsLambda.UnitTests;

/// <summary>
///     Records log calls so tests can assert on level, exception, and structured state.
///     Moq cannot proxy <see cref="ILogger{T}" /> when T is internal to another assembly.
/// </summary>
internal class CapturingLogger<T> : ILogger<T>
{
    public record Entry(LogLevel Level, Exception? Exception, string Message, IReadOnlyDictionary<string, object?> State);

    public List<Entry> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var values = state as IEnumerable<KeyValuePair<string, object?>> ?? [];
        Entries.Add(new Entry(logLevel, exception, formatter(state, exception),
            values.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)));
    }
}
