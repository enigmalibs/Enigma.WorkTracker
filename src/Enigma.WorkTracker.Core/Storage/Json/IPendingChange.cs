using System;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Core.Storage.Json;

/// <summary>
/// A change of one collection written beside its file and not in effect yet. The collection stays locked until this
/// is disposed, so several collections can change together.
/// </summary>
internal interface IPendingChange : IDisposable
{
    /// <summary>Puts the change in effect.</summary>
    void Commit();

    /// <summary>Puts a committed change back; does nothing when it was not committed.</summary>
    Task UndoAsync();
}
