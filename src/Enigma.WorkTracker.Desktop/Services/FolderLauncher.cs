using System;
using System.Diagnostics;
using System.IO;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Opens folders through the shell: Explorer on Windows, the desktop's file manager elsewhere.</summary>
public sealed class FolderLauncher : IFolderLauncher
{
    public void Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        Directory.CreateDirectory(path);
        using Process? process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
