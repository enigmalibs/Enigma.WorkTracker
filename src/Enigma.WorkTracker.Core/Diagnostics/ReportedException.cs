using System;

namespace Enigma.WorkTracker.Core.Diagnostics;

/// <summary>
/// A failure the application describes in its own words: its message is written for the user and may be shown.
/// The message of any other exception belongs in the log.
/// </summary>
public abstract class ReportedException : Exception
{
    protected ReportedException()
    {
    }

    protected ReportedException(string message)
        : base(message)
    {
    }

    protected ReportedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
