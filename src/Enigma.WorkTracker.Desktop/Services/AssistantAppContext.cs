using System;
using System.Globalization;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// Default <see cref="IAssistantAppContext"/>: the node selected on the Projects page, while that page is the
/// visible one.
/// </summary>
public sealed class AssistantAppContext : IAssistantAppContext
{
    private readonly ProjectsPageViewModel _projects;

    public AssistantAppContext(ProjectsPageViewModel projects)
    {
        _projects = projects;
    }

    public string? Describe()
    {
        if (!_projects.IsActive)
        {
            return null;
        }

        return _projects.SelectedNode switch
        {
            TopicNodeViewModel topic => $"{Project(topic.ProjectName, topic.ProjectId)} › topic \"{topic.Name}\" (id {Id(topic.Id)})",
            ProjectNodeViewModel project => Project(project.Name, project.Id),
            _ => null,
        };
    }

    private static string Project(string name, Guid id) => $"Open in the app: project \"{name}\" (id {Id(id)})";

    private static string Id(Guid id) => id.ToString("D", CultureInfo.InvariantCulture);
}
