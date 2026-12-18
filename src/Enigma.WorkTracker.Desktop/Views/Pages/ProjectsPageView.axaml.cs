using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

public partial class ProjectsPageView : UserControl
{
    public ProjectsPageView()
    {
        InitializeComponent();
    }

    // A click anywhere on a tile's header, outside its buttons, expands or collapses the tile.
    private void OnProjectHeaderTapped(object? sender, TappedEventArgs e)
    {
        if (!IsInButton(e.Source, sender) && sender is Control { DataContext: ProjectNodeViewModel project })
        {
            project.IsExpanded = !project.IsExpanded;
        }
    }

    // Compiled bindings have no event-to-command: a double click on a topic row, outside its buttons, opens it.
    private void OnTopicRowDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (!IsInButton(e.Source, sender)
            && sender is Control { DataContext: TopicNodeViewModel topic }
            && topic.Commands.Open.CanExecute(topic))
        {
            topic.Commands.Open.Execute(topic);
        }
    }

    // Whether the event came from a button of the row: the walk stops at the row itself.
    private static bool IsInButton(object? source, object? row)
    {
        if (source is not Visual visual)
        {
            return false;
        }

        foreach (Visual ancestor in visual.GetSelfAndVisualAncestors())
        {
            if (ReferenceEquals(ancestor, row))
            {
                return false;
            }

            if (ancestor is Button)
            {
                return true;
            }
        }

        return false;
    }
}
