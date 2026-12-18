namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// The services the Projects page acts through, resolved together so the page's constructor stays within the
/// house limit of four dependencies.
/// </summary>
public sealed record ProjectsPageActions(IWorkspaceEditor Editor, IWorkspaceExchanger Exchanger);
