using System;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>The thread that owns the window and everything bound to it.</summary>
public interface IUiDispatcher
{
    /// <summary>Whether the caller is on the UI thread.</summary>
    bool CheckAccess();

    /// <summary>Runs <paramref name="action"/> on the UI thread, later: also when the caller is on it.</summary>
    void Post(Action action);
}
