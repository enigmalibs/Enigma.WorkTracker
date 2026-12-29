using System;
using Enigma.WorkTracker.Core.Diagnostics;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>A storage back-end could not read or write its data.</summary>
public sealed class StorageException : ReportedException
{
    public StorageException(string message)
        : base(message)
    {
    }

    public StorageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
