using Enigma.WorkTracker.Desktop.Navigation;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>What a page needs of the window around it, resolved together so the page's constructor stays within the house limit of four dependencies.</summary>
public sealed record PageShell(IPageNavigator Navigator, IUserFeedback Feedback);
