using System.Threading.Tasks;
using System.Threading;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// Exports projects, topics, tasks and follow-ups to a file the user picks, and imports them from one, through a
/// dialog where the user chooses what goes in. Reports the outcome, a refusal or a failure to the user itself.
/// </summary>
public interface IWorkspaceExchanger
{
    Task ExportAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Imports the items the user picks from a file; <see langword="true"/> when the store may have changed, so the
    /// caller reloads.
    /// </summary>
    Task<bool> ImportAsync(CancellationToken cancellationToken = default);
}
