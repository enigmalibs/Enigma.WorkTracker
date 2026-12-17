using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Restarts the application: a process edge, like <see cref="Program"/>.</summary>
internal static class AppRestart
{
    /// <summary>The argument that lets the new instance wait for this one to release the instance lock.</summary>
    public const string RestartedArgument = "--restarted";

    public static void Restart()
    {
        string? executable = Environment.ProcessPath;
        if (executable is null || Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            throw new InvalidOperationException("The application cannot restart itself; start it again by hand.");
        }

        Process.Start(new ProcessStartInfo(executable, RestartedArgument) { UseShellExecute = false });
        desktop.Shutdown();
    }
}
