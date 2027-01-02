using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.Views.Assistant;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

/// <summary>The window around the pages: the library's shell, its navigation rail, and the assistant in its content.</summary>
[Collection<HeadlessCollection>]
public sealed class ShellTests(HeadlessSession session)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public Task TheShell_HasATitleBarAndANarrowRailOnTheLeft_AndNothingElse() => session.RunAsync(
        async shell =>
        {
            NavigationView rail = await shell.FindAsync<NavigationView>();

            Assert.Equal((Dock.Left, NavigationDisplayMode.SmallIconWithTooltip, NavigationOrientation.Vertical), (shell.Window.NavigationBarPlacement, rail.DisplayMode, rail.Orientation));
            Assert.Equal((ProductInformation.DisplayName, true), (shell.Window.Title, shell.Window.IsTitleVisible));
            Assert.IsType<Image>(shell.Window.TitleBarIcon);
            Assert.Equal(new CornerRadius(8), shell.Window.CornerRadius);

            // The application has no menu and no status, and its assistant is not the shell's panel.
            Assert.Equal((null, null, null), (shell.Window.MenuBar, shell.Window.StatusBar, shell.Window.RightPanel));
        },
        Ct);

    [Fact]
    public Task TheRail_AndTheNavigation_FollowEachOther() => session.RunAsync(
        async shell =>
        {
            NavigationView rail = await shell.FindAsync<NavigationView>(view => view.Items is { Count: 2 } && view.FooterItems is { Count: 1 });

            rail.SelectedItem = rail.Items![1];
            await shell.FindAsync<ProjectsPageView>();

            shell.Navigator.NavigateTo(AppPage.Settings);
            await shell.FindAsync<SettingsPageView>();
            Assert.Same(rail.FooterItems![0], rail.SelectedItem);
        },
        Ct);

    [Fact]
    public Task TheAssistant_OpensBesideThePage_AndLeavesItRoom() => session.RunAsync(
        async shell =>
        {
            shell.Navigator.NavigateTo(AppPage.Dashboard);
            shell.Get<AssistantPanelViewModel>().Open();
            DashboardPageView page = await shell.FindAsync<DashboardPageView>();
            AssistantPanelView panel = await shell.FindAsync<AssistantPanelView>(view => view.IsEffectivelyVisible && view.Bounds.Width > 400);
            Assert.Contains(Assert.IsAssignableFrom<Visual>(shell.Window.Content), panel.GetVisualAncestors());

            shell.Window.Width = shell.Window.MinWidth;
            await shell.WaitAsync(() => panel.Bounds.Width < 400, "a narrower panel");
            Assert.True(page.Bounds.Width >= 480, $"The page is {page.Bounds.Width} wide.");

            shell.Window.Width = 1280;
            await shell.WaitAsync(() => panel.Bounds.Width > 400, "the panel at its own width");
        },
        Ct);

    [Fact]
    public Task TheShortcuts_RefreshThePage_AndToggleTheAssistant() => session.RunAsync(
        async shell =>
        {
            PageReloader projects = shell.Get<ProjectsPageViewModel>().Reload;
            shell.Navigator.NavigateTo(AppPage.Projects);
            await shell.FindAsync<ProjectsPageView>();
            await shell.WaitAsync(() => !projects.IsLoading, "the projects");
            int loads = 0;
            projects.PropertyChanged += (_, e) => loads += e.PropertyName == nameof(PageReloader.IsLoading) && projects.IsLoading ? 1 : 0;

            shell.Window.KeyPress(Key.F5, RawInputModifiers.None, PhysicalKey.F5, null);
            await shell.WaitAsync(() => loads == 1 && !projects.IsLoading, "the projects again");

            AssistantPanelViewModel assistant = shell.Get<AssistantPanelViewModel>();
            shell.Window.KeyPress(Key.A, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.A, null);
            Assert.True(assistant.IsOpen);
            shell.Window.KeyPress(Key.A, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.A, null);
            Assert.False(assistant.IsOpen);
        },
        Ct);
}
