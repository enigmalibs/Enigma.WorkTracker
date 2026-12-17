using System;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>Builds the navigation rail and moves between its pages.</summary>
public interface IPageNavigator
{
    /// <summary>Installs the container page factory and adds the rail items; selects no page (startup does).</summary>
    void Initialize();

    /// <summary>Selects <paramref name="page"/> in the rail, which navigates to it.</summary>
    void NavigateTo(AppPage page);

    /// <summary>Navigates to the Projects page and selects the topic there.</summary>
    void OpenTopic(Guid topicId);
}
