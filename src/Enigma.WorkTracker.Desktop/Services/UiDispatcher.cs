using System;
using Avalonia.Threading;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IUiDispatcher"/> over Avalonia's.</summary>
public sealed class UiDispatcher : IUiDispatcher
{
    public bool CheckAccess() => Dispatcher.UIThread.CheckAccess();

    public void Post(Action action) => Dispatcher.UIThread.Post(action);
}
