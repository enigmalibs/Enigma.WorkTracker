using System;
using System.Collections.Generic;
using Enigma.WorkTracker.Core.Diagnostics;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>What the user reads about a failure.</summary>
public static class FailureText
{
    /// <summary>
    /// <paramref name="headline"/> (no final period) and the reason, when the application wrote it; the message of
    /// another exception stays in the log.
    /// </summary>
    /// <param name="advice">A last sentence: what the user can do about it.</param>
    public static string Describe(string headline, Exception exception, string? advice = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        string text = exception switch
        {
            ReportedException => $"{headline}: {exception.Message}",

            // Thrown by the services for an id nothing has any more; their message gives the id.
            KeyNotFoundException => $"{headline}: the item no longer exists.",
            _ => $"{headline}. The application's log has the details.",
        };
        return advice is null ? text : $"{text.TrimEnd('.')}. {advice}";
    }
}
