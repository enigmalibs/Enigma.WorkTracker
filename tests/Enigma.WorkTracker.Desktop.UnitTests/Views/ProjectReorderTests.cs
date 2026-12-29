using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Controls;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;
using Enigma.WorkTracker.Desktop.Views;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

/// <summary>The drag of the Projects page, from pointer events to the stored order.</summary>
[Collection<HeadlessCollection>]
public sealed class ProjectReorderTests(HeadlessSession session)
{
    [Fact]
    public Task ATopic_DraggedUnderTheNextOne_IsStoredThere() => session.RunAsync(
        async shell =>
        {
            ProjectsPageViewModel page = await OpenAsync(shell);

            Drag(shell, "Invoices", "Payroll");

            await shell.WaitAsync(() => page.Projects.First(p => p.Name == "ERP").Topics.Select(t => t.Name).SequenceEqual(["Payroll", "Invoices"]), "the new order of the topics");
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task AProject_DraggedUnderTheNextOne_IsStoredThere() => session.RunAsync(
        async shell =>
        {
            ProjectsPageViewModel page = await OpenAsync(shell);

            Drag(shell, "ERP", "Website");

            await shell.WaitAsync(() => page.Projects.Select(p => p.Name).SequenceEqual(["Website", "ERP"]), "the new order of the projects");
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task ARenamedTopic_KeepsItsRow_AndTheFocusOnIt() => session.RunAsync(
        async shell =>
        {
            await OpenAsync(shell);
            WorkCard card = Assert.IsType<WorkCard>(Tile(shell, "Payroll"));
            Control focused = card.GetSelfAndVisualDescendants().OfType<Control>().First(control => control.Focusable);
            Assert.True(focused.Focus(NavigationMethod.Tab));
            TopicNodeViewModel topic = Assert.IsType<TopicNodeViewModel>(card.DataContext);

            await shell.Get<ITopicService>().UpdateAsync(topic.Id, new TopicDraft { ProjectId = topic.ProjectId, Name = "Salaries" }, TestContext.Current.CancellationToken);
            await shell.WaitAsync(() => card.Header as string == "Salaries", "the new name on the same card");

            Assert.True(focused.IsFocused);
            Assert.Same(card, Tile(shell, "Salaries"));
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task ADrag_EndsWhenItsRowsChange_NotWhenTheirTextsDo() => session.RunAsync(
        async shell =>
        {
            ProjectsPageViewModel page = await OpenAsync(shell);
            ProjectNodeViewModel erp = page.Projects.First(p => p.Name == "ERP");
            Point from = PointOf(shell, Handle(shell, "Invoices"), 0.5);
            shell.Window.MouseDown(from, MouseButton.Left);
            shell.Window.MouseMove(from + new Point(0, 12), RawInputModifiers.LeftMouseButton);
            Assert.True(Ghost(shell).IsVisible);

            await shell.Get<IProjectService>().UpdateAsync(erp.Id, new ProjectDraft { Name = "ERP 2" }, TestContext.Current.CancellationToken);
            await shell.WaitAsync(() => erp.Name == "ERP 2", "the new name");
            Assert.True(Ghost(shell).IsVisible);

            await shell.Get<ITopicService>().CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Orders" }, TestContext.Current.CancellationToken);
            await shell.WaitAsync(() => erp.Topics.Count == 3, "the new topic");
            Assert.False(Ghost(shell).IsVisible);
            shell.Window.MouseUp(from, MouseButton.Left);
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task AClick_OnAProjectsHeader_OrOnItsCaret_TogglesTheTileOnce() => session.RunAsync(
        async shell =>
        {
            ProjectNodeViewModel project = (await OpenAsync(shell)).Projects.First(p => p.Name == "ERP");
            Control header = Assert.IsAssignableFrom<Control>(Handle(shell, "ERP"));
            Button caret = header.GetVisualDescendants().OfType<Button>().First();
            Assert.True(project.IsExpanded);

            Click(shell, header);
            Assert.False(project.IsExpanded);

            Click(shell, caret);
            Assert.True(project.IsExpanded);
        },
        TestContext.Current.CancellationToken);

    /// <summary>ERP with the topics Invoices and Payroll, then Website.</summary>
    private static async Task<ProjectsPageViewModel> OpenAsync(HeadlessShell shell)
    {
        Project erp = (await shell.Get<IWorkspaceService>().GetOverviewAsync(cancellationToken: TestContext.Current.CancellationToken)).Projects.Single().Project;
        await shell.Get<ITopicService>().CreateAsync(new TopicDraft { ProjectId = erp.Id, Name = "Payroll" }, TestContext.Current.CancellationToken);
        await shell.Get<IProjectService>().CreateAsync(new ProjectDraft { Name = "Website" }, TestContext.Current.CancellationToken);

        shell.Navigator.NavigateTo(AppPage.Projects);
        ProjectsPageViewModel page = shell.Get<ProjectsPageViewModel>();
        await shell.FindAsync<ProjectsPageView>(_ => page is { Reload.IsLoading: false, Projects.Count: 2 });
        await shell.WaitAsync(() => Tile(shell, "Payroll") is { Bounds.Height: > 0 } && Tile(shell, "Website") is { Bounds.Height: > 0 }, "the rows");
        return page;
    }

    // From the middle of a row's handle to just above the bottom edge of another row: the gap below that one.
    private static void Drag(HeadlessShell shell, string moved, string onto)
    {
        Point from = PointOf(shell, Handle(shell, moved), 0.5);
        shell.Window.MouseDown(from, MouseButton.Left);
        shell.Window.MouseMove(from + new Point(0, 12), RawInputModifiers.LeftMouseButton);
        Assert.True(Ghost(shell).IsVisible);
        Assert.NotNull(Ghost(shell).ItemTemplate);

        Point to = PointOf(shell, Tile(shell, onto), 0.95);
        shell.Window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        shell.Window.MouseUp(to, MouseButton.Left);
        Assert.False(Ghost(shell).IsVisible);
    }

    private static void Click(HeadlessShell shell, Control control)
    {
        Point point = PointOf(shell, control, 0.5);
        shell.Window.MouseDown(point, MouseButton.Left);
        shell.Window.MouseUp(point, MouseButton.Left);
    }

    private static ItemsControl Ghost(HeadlessShell shell)
        => shell.Window.GetVisualDescendants().OfType<ItemsControl>().Single(list => list.Name == "DragGhost");

    private static Point PointOf(HeadlessShell shell, Control? row, double share)
    {
        Assert.NotNull(row);
        Point? point = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height * share), shell.Window);
        Assert.NotNull(point);
        return point.Value;
    }

    /// <summary>What the drag starts on: a project's header, a topic's card.</summary>
    private static Control? Handle(HeadlessShell shell, string name) => Part(shell, name, ReorderPart.GetIsHandle);

    /// <summary>The whole row: an expanded project is taller than its header.</summary>
    private static Control? Tile(HeadlessShell shell, string name) => Part(shell, name, ReorderPart.GetIsTile);

    private static Control? Part(HeadlessShell shell, string name, Func<Control, bool> isPart)
        => shell.Window.GetVisualDescendants().OfType<Control>()
            .FirstOrDefault(control => control.DataContext is WorkspaceNodeViewModel node && node.Name == name && isPart(control));
}
