using System.Threading.Tasks;
using System.Threading;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Asks the user for a file or a folder; <see langword="null"/> when they close the picker without choosing.</summary>
public interface IPathPicker
{
    /// <summary>The folder of the JSON storage.</summary>
    Task<string?> PickDataFolderAsync(CancellationToken cancellationToken = default);

    /// <summary>The SQLite database: an existing one, or the name of a new one.</summary>
    Task<string?> PickSqliteFileAsync(CancellationToken cancellationToken = default);

    /// <summary>The Claude Code executable.</summary>
    Task<string?> PickClaudeExecutableAsync(CancellationToken cancellationToken = default);

    /// <summary>Where to write an export; the name offered carries today's date.</summary>
    Task<string?> PickExportTargetAsync(CancellationToken cancellationToken = default);

    /// <summary>An export file to import.</summary>
    Task<string?> PickImportFileAsync(CancellationToken cancellationToken = default);
}
