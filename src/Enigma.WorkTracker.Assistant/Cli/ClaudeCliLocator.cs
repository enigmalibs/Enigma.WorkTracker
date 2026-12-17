using System;
using System.IO;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>Finds the Claude Code executable.</summary>
public interface IClaudeCliLocator
{
    /// <summary>The native Claude Code executable, or <see langword="null"/> when none is found.</summary>
    string? Locate();
}

/// <summary>
/// The configured path when that file exists; else <c>claude.exe</c> (Windows) or <c>claude</c> found in
/// <c>PATH</c>; else <c>~/.local/bin</c>. Script shims (<c>.cmd</c>, <c>.bat</c>, <c>.ps1</c>) are never
/// returned: launching them with arbitrary arguments is a quoting hazard.
/// </summary>
public sealed class ClaudeCliLocator : IClaudeCliLocator
{
    private readonly IAppSettingsStore _settings;
    private readonly Func<string, string?> _getEnvironmentVariable;
    private readonly Func<string, bool> _fileExists;
    private readonly string _userProfile;
    private readonly bool _isWindows;

    public ClaudeCliLocator(IAppSettingsStore settings)
        : this(
            settings,
            Environment.GetEnvironmentVariable,
            File.Exists,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            OperatingSystem.IsWindows())
    {
    }

    internal ClaudeCliLocator(
        IAppSettingsStore settings,
        Func<string, string?> getEnvironmentVariable,
        Func<string, bool> fileExists,
        string userProfile,
        bool isWindows)
    {
        _settings = settings;
        _getEnvironmentVariable = getEnvironmentVariable;
        _fileExists = fileExists;
        _userProfile = userProfile;
        _isWindows = isWindows;
    }

    public string? Locate()
    {
        string? configured = _settings.Current.Assistant.ClaudeExecutablePath?.Trim().Trim('"');
        if (!string.IsNullOrEmpty(configured) && IsNativeExecutable(configured) && _fileExists(configured))
        {
            return configured;
        }

        string fileName = _isWindows ? "claude.exe" : "claude";
        string? path = _getEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(path))
        {
            foreach (string directory in path.Split(_isWindows ? ';' : ':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                string candidate = Path.Combine(directory.Trim('"'), fileName);
                if (_fileExists(candidate))
                {
                    return candidate;
                }
            }
        }

        if (!string.IsNullOrEmpty(_userProfile))
        {
            string candidate = Path.Combine(_userProfile, ".local", "bin", fileName);
            if (_fileExists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool IsNativeExecutable(string path)
    {
        string extension = Path.GetExtension(path);
        return !extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase)
            && !extension.Equals(".bat", StringComparison.OrdinalIgnoreCase)
            && !extension.Equals(".ps1", StringComparison.OrdinalIgnoreCase);
    }
}
