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
