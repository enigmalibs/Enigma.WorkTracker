using System.Collections.Generic;

namespace Enigma.WorkTracker.Core.Storage.Json;

/// <summary>The on-disk shape of a collection file.</summary>
internal sealed class JsonEnvelope<T>
{
    public int SchemaVersion { get; set; }

    public List<T>? Items { get; set; }
}
