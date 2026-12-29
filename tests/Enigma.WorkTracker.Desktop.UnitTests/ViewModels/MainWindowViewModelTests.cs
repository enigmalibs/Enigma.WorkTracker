using System.ComponentModel;
using System.Threading.Tasks;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels;

/// <summary>In the real window: F5 goes to the page that the navigation shows, which is a control.</summary>
[Collection<HeadlessCollection>]
public sealed class MainWindowViewModelTests
{
    private readonly HeadlessSession _session;

    public MainWindowViewModelTests(HeadlessSession session) => _session = session;

    [Fact]
    public Task Refresh_ReloadsThePageShown_AndDoesNothingOnAPageWithoutOne() => _session.RunAsync(
        async shell =>
        {
            PageReloader projects = shell.Get<ProjectsPageViewModel>().Reload;
            MainWindowViewModel window = shell.Get<MainWindowViewModel>();
            shell.Navigator.NavigateTo(AppPage.Projects);
            await shell.FindAsync<ProjectsPageView>();
            await shell.WaitAsync(() => !projects.IsLoading, "the projects");

            int loads = 0;
            void Count(object? sender, PropertyChangedEventArgs e) => loads += e.PropertyName == nameof(PageReloader.IsLoading) && projects.IsLoading ? 1 : 0;
            projects.PropertyChanged += Count;

            await window.RefreshCommand.ExecuteAsync(null);
            Assert.Equal(1, loads);

            shell.Navigator.NavigateTo(AppPage.Settings);
            await shell.FindAsync<SettingsPageView>();
            await window.RefreshCommand.ExecuteAsync(null);
            Assert.Equal(1, loads);
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task APageThatAsksForTheAssistant_OpensThePanel_WithItsSuggestion() => _session.RunAsync(
        shell =>
        {
            AssistantPanelViewModel panel = shell.Get<MainWindowViewModel>().Assistant;
            Assert.False(panel.IsOpen);

            shell.Get<DashboardPageViewModel>().AskAssistantCommand.Execute(null);

            Assert.Equal((true, "What should I focus on today?"), (panel.IsOpen, panel.SuggestedPrompt));
            return Task.CompletedTask;
        },
        TestContext.Current.CancellationToken);
}
