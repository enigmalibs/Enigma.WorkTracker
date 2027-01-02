using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Enigma.WorkTracker.Desktop.Views.Assistant;
using Enigma.WorkTracker.Desktop.Views.Dialogs;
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

    [Fact]
    public Task TheTitleBar_SwitchesTheTheme_AndSettingsFollows() => session.RunAsync(
        async shell =>
        {
            IThemeService theme = shell.Get<IThemeService>();
            AppearanceSettingsViewModel section = shell.Get<AppearanceSettingsViewModel>();
            try
            {
                section.SelectedTheme = AppTheme.Dark;
                ShellTitleBarButton button = await shell.FindAsync<ShellTitleBarButton>(view => AutomationProperties.GetName(view) == "Switch to the light theme");

                Click(shell, button);
                Assert.Equal((false, AppTheme.Light, "Switch to the dark theme"), (theme.IsDark, section.SelectedTheme, AutomationProperties.GetName(button)));
                await shell.WaitAsync(() => shell.Get<IAppSettingsStore>().Current.Theme == AppTheme.Light, "the saved theme");

                Click(shell, button);
                Assert.Equal((true, AppTheme.Dark), (theme.IsDark, section.SelectedTheme));
            }
            finally
            {
                // The application is shared by the tests.
                theme.Apply(AppTheme.System);
            }
        },
        Ct);

    [Fact]
    public Task TheTitleBar_OpensSettings_AndTheAboutDialog() => session.RunAsync(
        async shell =>
        {
            shell.Navigator.NavigateTo(AppPage.Dashboard);
            await shell.FindAsync<DashboardPageView>();

            Click(shell, await shell.FindAsync<ShellTitleBarButton>(view => AutomationProperties.GetName(view) == "Settings"));
            await shell.FindAsync<SettingsPageView>();

            Click(shell, await shell.FindAsync<ShellTitleBarButton>(view => AutomationProperties.GetName(view) == "About"));
            await shell.FindAsync<AboutView>();
            await shell.Get<IContentDialogService>().HideAsync();
        },
        Ct);

    private static void Click(HeadlessShell shell, Control control)
    {
        shell.Window.UpdateLayout();
        Point? middle = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), shell.Window);
        Assert.NotNull(middle);
        shell.Window.MouseDown(middle.Value, MouseButton.Left);
        shell.Window.MouseUp(middle.Value, MouseButton.Left);
    }
}
