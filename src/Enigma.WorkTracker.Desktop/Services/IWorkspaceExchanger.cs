using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// Exports projects, topics, tasks and follow-ups to a file the user picks, through a dialog where they choose
/// what goes in. Reports the outcome, a refusal or a failure to the user itself.
/// </summary>
public interface IWorkspaceExchanger
{
    Task ExportAsync();
}
