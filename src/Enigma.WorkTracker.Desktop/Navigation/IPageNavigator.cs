using System;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>Builds the navigation rail, moves between its pages and opens the assistant panel beside them.</summary>
public interface IPageNavigator
{
    /// <summary>Installs the container page factory and adds the rail items; selects no page (startup does).</summary>
    void Initialize();

    /// <summary>Selects <paramref name="page"/> in the rail, which navigates to it.</summary>
    void NavigateTo(AppPage page);

    /// <summary>Shows the page of the topic.</summary>
    void OpenTopic(Guid topicId);

    /// <summary>Loads the task editor and shows its page; reports an error and stays when the task cannot be opened.</summary>
    Task OpenTaskEditorAsync(TaskEditorRequest request);

    /// <summary>Loads the follow-up editor and shows its page; reports an error and stays when the follow-up cannot be opened.</summary>
    Task OpenFollowUpEditorAsync(FollowUpEditorRequest request);

    /// <summary>Leaves an editor page: back to the Dashboard, or to the page of <paramref name="topicId"/>.</summary>
    void ReturnFromEditor(EditorOrigin origin, Guid topicId);

    /// <summary>
    /// Opens the assistant panel beside the current page, with <paramref name="suggestedPrompt"/> as its input box's
    /// placeholder: Enter sends it, typing replaces it.
    /// </summary>
    void OpenAssistant(string suggestedPrompt);
}
