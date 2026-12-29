using System.Threading.Tasks;
using System.Threading;
using Avalonia.Controls;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>Makes the pages the navigation shows: a new view each time, bound to its ViewModel.</summary>
public interface IPageFactory
{
    /// <summary>A page of the rail.</summary>
    Control Create(AppPage page);

    /// <summary>The page of a topic, whose id is its navigation parameter.</summary>
    Control CreateTopic();

    /// <summary>The task editor, loaded; <see langword="null"/> when the task could not be opened, which the user was told.</summary>
    Task<Control?> CreateTaskEditorAsync(TaskEditorRequest request, CancellationToken cancellationToken = default);

    /// <summary>The follow-up editor, loaded; <see langword="null"/> when the follow-up could not be opened, which the user was told.</summary>
    Task<Control?> CreateFollowUpEditorAsync(FollowUpEditorRequest request, CancellationToken cancellationToken = default);
}
