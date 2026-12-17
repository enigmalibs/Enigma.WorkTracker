using System;
using System.Collections.Generic;
using System.IO;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>Finds a Chromium-based browser able to print a page to PDF headlessly.</summary>
public interface IBrowserLocator
{
    /// <summary>The browser executable, or <see langword="null"/> when none is found.</summary>
    string? Locate();
}

/// <summary>
/// Microsoft Edge first (it ships with Windows), then Google Chrome or Chromium: in their usual
/// installation folders, then in <c>PATH</c>.
/// </summary>
public sealed class BrowserLocator : IBrowserLocator
{
    private static readonly string[] WindowsNames = ["msedge.exe", "chrome.exe"];
    private static readonly string[] UnixNames = ["microsoft-edge", "microsoft-edge-stable", "google-chrome", "google-chrome-stable", "chromium", "chromium-browser"];

    private readonly Func<string, string?> _getEnvironmentVariable;
    private readonly Func<string, bool> _fileExists;
    private readonly bool _isWindows;

    public BrowserLocator()
        : this(Environment.GetEnvironmentVariable, File.Exists, OperatingSystem.IsWindows())
    {
    }

    internal BrowserLocator(Func<string, string?> getEnvironmentVariable, Func<string, bool> fileExists, bool isWindows)
    {
        _getEnvironmentVariable = getEnvironmentVariable;
        _fileExists = fileExists;
        _isWindows = isWindows;
    }

    public string? Locate()
    {
        foreach (string candidate in Candidates())
        {
            if (_fileExists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private IEnumerable<string> Candidates()
    {
        if (_isWindows)
        {
            foreach (string variable in (string[])["ProgramFiles(x86)", "ProgramFiles", "LocalAppData"])
            {
                if (_getEnvironmentVariable(variable) is { Length: > 0 } folder)
                {
                    yield return Path.Combine(folder, "Microsoft", "Edge", "Application", "msedge.exe");
                }
            }

            foreach (string variable in (string[])["ProgramFiles", "ProgramFiles(x86)", "LocalAppData"])
            {
                if (_getEnvironmentVariable(variable) is { Length: > 0 } folder)
                {
                    yield return Path.Combine(folder, "Google", "Chrome", "Application", "chrome.exe");
                }
            }
        }
        else
        {
            yield return "/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge";
            yield return "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome";
        }

        string? path = _getEnvironmentVariable("PATH");
        if (string.IsNullOrEmpty(path))
        {
            yield break;
        }

        foreach (string name in _isWindows ? WindowsNames : UnixNames)
        {
            foreach (string directory in path.Split(_isWindows ? ';' : ':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                yield return Path.Combine(directory.Trim('"'), name);
            }
        }
    }
}
