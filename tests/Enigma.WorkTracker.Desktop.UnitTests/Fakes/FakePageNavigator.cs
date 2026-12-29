using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.WorkTracker.Desktop.Navigation;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IPageNavigator"/> that notes where it was sent, and goes nowhere.</summary>
public sealed class FakePageNavigator : IPageNavigator
{
    /// <summary>One line per call: the page, "Topic", "TaskEditor", "FollowUpEditor", "Return:origin" or "Assistant".</summary>
    public List<string> Visited { get; } = [];

    public void Initialize()
    {
    }

    public void NavigateTo(AppPage page) => Visited.Add(page.ToString());

    public void OpenTopic(Guid topicId) => Visited.Add("Topic");

    public Task OpenTaskEditorAsync(TaskEditorRequest request)
    {
        Visited.Add("TaskEditor");
        return Task.CompletedTask;
    }

    public Task OpenFollowUpEditorAsync(FollowUpEditorRequest request)
    {
        Visited.Add("FollowUpEditor");
        return Task.CompletedTask;
    }

    public void ReturnFromEditor(EditorOrigin origin, Guid topicId) => Visited.Add($"Return:{origin}");

    public void OpenAssistant(string suggestedPrompt) => Visited.Add("Assistant");
}
