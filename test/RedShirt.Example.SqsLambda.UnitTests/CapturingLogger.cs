using Microsoft.Extensions.Logging;

namespace RedShirt.Example.SqsLambda.UnitTests;

/// <summary>
///     Records log calls so tests can assert on level, exception, structured state, and active scopes.
///     Moq cannot proxy <see cref="ILogger{T}" /> when T is internal to another assembly.
/// </summary>
internal class CapturingLogger<T> : ILogger<T>
{
    private readonly List<object> _activeScopes = [];

    public List<Entry> Entries { get; } = [];

    public IDisposable BeginScope<TState>(TState state) where TState : notnull
    {
        lock (_activeScopes)
        {
            _activeScopes.Add(state);
        }

        return new Scope(this, state);
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return true;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var values = state as IEnumerable<KeyValuePair<string, object?>> ?? [];
        lock (_activeScopes)
        {
            Entries.Add(new Entry(logLevel, exception, formatter(state, exception),
                values.ToDictionary(kvp => kvp.Key, kvp => kvp.Value), _activeScopes.ToList()));
        }
    }

    public record Entry(
        LogLevel Level,
        Exception? Exception,
        string Message,
        IReadOnlyDictionary<string, object?> State,
        IReadOnlyList<object> Scopes);

    private sealed class Scope(CapturingLogger<T> owner, object state) : IDisposable
    {
        public void Dispose()
        {
            lock (owner._activeScopes)
            {
                owner._activeScopes.Remove(state);
            }
        }
    }
}