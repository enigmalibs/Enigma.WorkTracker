using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Assistant.UnitTests.Fakes;

/// <summary>An <see cref="ILoggerFactory"/> that keeps every log entry, from any thread, for the test to read.</summary>
public sealed class RecordingLoggerFactory : ILoggerFactory
{
    private readonly ConcurrentQueue<(string Logger, LogLevel Level, string Message)> _entries = new();

    /// <summary>The formatted messages written at <paramref name="level"/> by the logger named <paramref name="logger"/>.</summary>
    public IReadOnlyList<string> Messages(LogLevel level, string logger)
        => [.. _entries.Where(entry => entry.Level == level && entry.Logger == logger).Select(entry => entry.Message)];

    public ILogger CreateLogger(string categoryName) => new RecordingLogger(categoryName, _entries);

    public void AddProvider(ILoggerProvider provider)
    {
        // Entries are kept here; other providers are not needed.
    }

    public void Dispose()
    {
    }

    private sealed class RecordingLogger(string name, ConcurrentQueue<(string Logger, LogLevel Level, string Message)> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            entries.Enqueue((name, logLevel, formatter(state, exception)));
        }
    }
}
