using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Exchange;

/// <summary>Exports projects, topics, tasks and follow-ups to one file, and reads such a file back.</summary>
public interface IWorkspaceExchangeService
{
    /// <summary>
    /// Reads every project, topic, task and follow-up of the store, archived ones included, in the order an export
    /// writes them. An item whose parent is missing is left out.
    /// </summary>
    Task<WorkspaceData> ReadWorkspaceAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes <paramref name="data"/> to <paramref name="filePath"/>, replacing the file if it exists. Throws a
    /// <see cref="DomainValidationException"/> when the data is not valid and an <see cref="ExchangeFileException"/>
    /// when the file cannot be written; in both cases no file is left behind.
    /// </summary>
    Task ExportAsync(string filePath, WorkspaceData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads and validates the export file <paramref name="filePath"/> and finds which of its items the store holds.
    /// Throws an <see cref="ExchangeFileException"/> naming the file when it cannot be read or is not valid.
    /// </summary>
    Task<ImportFile> ReadFileAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes <paramref name="data"/> to the store, matching items by id: an unknown id is created, a stored id is
    /// replaced by the given version (timestamps included); nothing is deleted. An existing project or topic keeps
    /// its position; a new one goes after the existing ones, in the given order. Throws a
    /// <see cref="DomainValidationException"/>, before any write, when the data is not valid or a name is held by
    /// another stored item. Without a transaction: parents are written first, so a failure half-way leaves a valid
    /// tree, and importing the same data again finishes the job.
    /// </summary>
    Task<ImportResult> ImportAsync(WorkspaceData data, CancellationToken cancellationToken = default);
}
