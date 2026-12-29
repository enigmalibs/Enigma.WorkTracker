using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>Asks the installed Claude Code for its version and, for the subscription, its sign-in state.</summary>
public interface IClaudeCliStatusService
{
    Task<ClaudeCliStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}
