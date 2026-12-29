using System;
using Enigma.WorkTracker.Core.Diagnostics;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>The export file could not be written, or the import file could not be read or is not valid.</summary>
public sealed class ExchangeFileException : ReportedException
{
    public ExchangeFileException(string message)
        : base(message)
    {
    }

    public ExchangeFileException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
