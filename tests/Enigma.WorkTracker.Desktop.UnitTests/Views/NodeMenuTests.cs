using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;
using Enigma.WorkTracker.Desktop.Views;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

/// <summary>The rows of the projects page share one menu: it must act on the row it was opened on.</summary>
[Collection<HeadlessCollection>]
public sealed class NodeMenuTests(HeadlessSession session)
{
    [Fact]
    public Task TheMenu_HoldsTheActionsOfItsRow_WhicheverRowItWasOpenedOnBefore() => session.RunAsync(
        async shell =>
        {
            shell.Navigator.NavigateTo(AppPage.Projects);
            ProjectsPageView page = await shell.FindAsync<ProjectsPageView>(view => Row<TopicNodeViewModel>(view) is not null);
            Control? project = Row<ProjectNodeViewModel>(page);
            Control? topic = Row<TopicNodeViewModel>(page);
            string[] ofAProject = ["New topic", "Edit", "Move up", "Move down", "Archive", "Delete"];
            string[] ofATopic = ["Open", "Edit", "Move up", "Move down", "Archive", "Delete"];

            Assert.Equal(ofAProject, Open(project));
            Assert.Equal(ofATopic, Open(topic));
            Assert.Equal(ofAProject, Open(project));
        },
        TestContext.Current.CancellationToken);

    private static Control? Row<TNode>(ProjectsPageView page)
        where TNode : WorkspaceNodeViewModel
        => page.GetVisualDescendants().OfType<Control>().FirstOrDefault(control => control.DataContext is TNode && ReorderPart.GetIsHandle(control));

    /// <summary>Opens the row's menu; its visible items, which must all take the row.</summary>
    private static List<string?> Open(Control? row)
    {
        Assert.NotNull(row?.ContextMenu);
        row.ContextMenu.Open(row);
        List<MenuItem> items = [.. row.ContextMenu.Items.OfType<MenuItem>().Where(item => item.IsVisible)];
        Assert.All(items, item => Assert.Same(row.DataContext, item.CommandParameter), throwIfEmpty: true);
        Assert.All(items, item => Assert.NotNull(item.Command));
        List<string?> headers = [.. items.Select(item => item.Header as string)];
        row.ContextMenu.Close();
        return headers;
    }
}
