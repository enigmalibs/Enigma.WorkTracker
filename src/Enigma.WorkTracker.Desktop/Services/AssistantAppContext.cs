using System;
using System.Globalization;
using Enigma.WorkTracker.Desktop.Navigation;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// Default <see cref="IAssistantAppContext"/>: the topic of the topic page, while that page is the visible one.
/// </summary>
public sealed class AssistantAppContext : IAssistantAppContext
{
    private readonly CurrentTopic _topic;

    public AssistantAppContext(CurrentTopic topic) => _topic = topic;

    public string? Describe()
    {
        if (_topic is not { IsShown: true, Location: { } location })
        {
            return null;
        }

        return $"Open in the app: project \"{location.ProjectName}\" (id {Id(location.ProjectId)}) › topic \"{location.TopicName}\" (id {Id(location.TopicId)})";
    }

    private static string Id(Guid id) => id.ToString("D", CultureInfo.InvariantCulture);
}
