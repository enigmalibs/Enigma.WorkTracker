using System;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>A storage back-end could not read or write its data.</summary>
public sealed class StorageException : Exception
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
