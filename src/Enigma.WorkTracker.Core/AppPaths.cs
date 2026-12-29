using System;
using System.IO;

namespace Enigma.WorkTracker.Core;

/// <summary>The per-user directories and files of the application.</summary>
public interface IAppPaths
{
    /// <summary>The application home directory.</summary>
    string RootDirectory { get; }

    /// <summary><c>&lt;root&gt;/settings.json</c>.</summary>
    string SettingsFilePath { get; }

    /// <summary><c>&lt;root&gt;/data</c>: the default location of the JSON and SQLite storage.</summary>
    string DefaultDataDirectory { get; }

    /// <summary><c>&lt;root&gt;/assistant</c>: the working directory of the AI assistant.</summary>
    string AssistantDirectory { get; }

    /// <summary><c>&lt;root&gt;/files</c>: where the assistant saves the files it creates, unless told otherwise.</summary>
    string FilesDirectory { get; }

    /// <summary><c>&lt;root&gt;/logs</c>.</summary>
    string LogsDirectory { get; }

    /// <summary>
    /// Creates the root directory and its sub-directories when they are missing, for the current user only.
    /// </summary>
    void EnsureCreated();
}

/// <summary>Default <see cref="IAppPaths"/> rooted at a given directory.</summary>
public sealed class AppPaths : IAppPaths
{
    /// <summary>The environment variable that overrides the application home directory.</summary>
    public const string HomeEnvironmentVariable = "ENIGMA_WORKTRACKER_HOME";

    private readonly bool _isDefaultRoot;

    public AppPaths(string rootDirectory)
        : this(rootDirectory, isDefaultRoot: false)
    {
    }

    /// <param name="rootDirectory">The application home directory.</param>
    /// <param name="isDefaultRoot">
    /// The application chose the root, so an existing one is closed to other users too. A root the user chose
    /// may be shared on purpose and keeps its mode.
    /// </param>
    internal AppPaths(string rootDirectory, bool isDefaultRoot)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            throw new ArgumentException("The root directory must not be empty.", nameof(rootDirectory));
        }

        RootDirectory = Path.GetFullPath(rootDirectory);
        _isDefaultRoot = isDefaultRoot;
    }

    public string RootDirectory { get; }

    public string SettingsFilePath => Path.Combine(RootDirectory, "settings.json");

    public string DefaultDataDirectory => Path.Combine(RootDirectory, "data");

    public string AssistantDirectory => Path.Combine(RootDirectory, "assistant");

    public string FilesDirectory => Path.Combine(RootDirectory, "files");

    public string LogsDirectory => Path.Combine(RootDirectory, "logs");

    /// <summary>
    /// Returns the paths rooted at <see cref="HomeEnvironmentVariable"/> when it is set, else at
    /// <c>%APPDATA%/Enigma.WorkTracker</c>.
    /// </summary>
    public static AppPaths CreateDefault()
    {
        string? overridden = Environment.GetEnvironmentVariable(HomeEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(overridden))
        {
            return new AppPaths(overridden);
        }

        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return new AppPaths(Path.Combine(appData, "Enigma.WorkTracker"), isDefaultRoot: true);
    }

    public void EnsureCreated()
    {
        foreach (string directory in (string[])[RootDirectory, DefaultDataDirectory, AssistantDirectory, FilesDirectory, LogsDirectory])
        {
            OwnerOnly.CreateDirectory(directory);
            if (_isDefaultRoot)
            {
                TryRestrict(directory);
            }
        }
    }

    // Not reported: the log is one of these folders and is not open yet. The files that hold secrets are
    // restricted one by one, and that is logged.
    private static void TryRestrict(string directory)
    {
        try
        {
            OwnerOnly.RestrictDirectory(directory);
        }
        catch (IOException)
        {
            // A file system without modes.
        }
        catch (UnauthorizedAccessException)
        {
            // The folder belongs to another user.
        }
    }
}
