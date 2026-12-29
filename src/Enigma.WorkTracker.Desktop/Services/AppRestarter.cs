using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IAppRestarter"/> over the running executable and the desktop lifetime.</summary>
public sealed class AppRestarter : IAppRestarter
{
    /// <summary>The argument that lets the new instance wait for this one to release the instance lock.</summary>
    internal const string RestartedArgument = "--restarted";

    public void Restart()
    {
        string? executable = Environment.ProcessPath;
        if (executable is null || Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            throw new InvalidOperationException("The application cannot restart itself: its executable or its desktop lifetime is unknown.");
        }

        using (Process.Start(new ProcessStartInfo(executable, RestartedArgument) { UseShellExecute = false }))
        {
            // Only the handle is released: the new instance goes on.
        }

        desktop.Shutdown();
    }
}
