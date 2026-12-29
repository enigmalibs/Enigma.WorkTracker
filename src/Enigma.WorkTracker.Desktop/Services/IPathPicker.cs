using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Asks the user for a file or a folder; <see langword="null"/> when they close the picker without choosing.</summary>
public interface IPathPicker
{
    /// <summary>The folder of the JSON storage.</summary>
    Task<string?> PickDataFolderAsync();

    /// <summary>The SQLite database: an existing one, or the name of a new one.</summary>
    Task<string?> PickSqliteFileAsync();

    /// <summary>The Claude Code executable.</summary>
    Task<string?> PickClaudeExecutableAsync();

    /// <summary>Where to write an export, <paramref name="suggestedName"/> (without extension) offered as its name.</summary>
    Task<string?> PickExportTargetAsync(string suggestedName);

    /// <summary>An export file to import.</summary>
    Task<string?> PickImportFileAsync();
}
