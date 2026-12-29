using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Avalonia;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // One instance per home directory: the storage keeps an in-memory cache, so a second
        // instance over the same files would overwrite the first one's changes.
        using Mutex instanceMutex = new(initiallyOwned: true, BuildMutexName(AppPaths.CreateDefault().RootDirectory), out bool createdNew);
        if (!createdNew && !WaitForPreviousInstance(instanceMutex, args))
        {
            return;
        }

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        finally
        {
            instanceMutex.ReleaseMutex();
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();

    // A restart (from the storage settings) starts the new process before the old one exits: it waits
    // for the lock instead of giving up. Any other second instance exits at once.
    private static bool WaitForPreviousInstance(Mutex instanceMutex, string[] args)
    {
        if (Array.IndexOf(args, AppRestarter.RestartedArgument) < 0)
        {
            return false;
        }

        try
        {
            return instanceMutex.WaitOne(TimeSpan.FromSeconds(30));
        }
        catch (AbandonedMutexException)
        {
            // The previous instance ended without releasing the lock: this one now owns it.
            return true;
        }
    }

    private static string BuildMutexName(string rootDirectory)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(rootDirectory.ToUpperInvariant()));
        return "Enigma.WorkTracker-" + Convert.ToHexString(hash)[..16];
    }
}
