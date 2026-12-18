using System;
using System.Globalization;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// Default <see cref="IAssistantAppContext"/>: the topic of the topic page, while that page is the visible one.
/// </summary>
public sealed class AssistantAppContext : IAssistantAppContext
{
    private readonly TopicPageViewModel _topicPage;

    public AssistantAppContext(TopicPageViewModel topicPage)
    {
        _topicPage = topicPage;
    }

    public string? Describe()
    {
        if (!_topicPage.IsActive || _topicPage.Location is not TopicLocation location)
        {
            return null;
        }

        return $"Open in the app: project \"{location.ProjectName}\" (id {Id(location.ProjectId)}) › topic \"{location.TopicName}\" (id {Id(location.TopicId)})";
    }

    private static string Id(Guid id) => id.ToString("D", CultureInfo.InvariantCulture);
}
