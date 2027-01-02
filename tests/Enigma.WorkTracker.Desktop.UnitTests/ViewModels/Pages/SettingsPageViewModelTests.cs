using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Enigma.WorkTracker.Desktop.Views.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

/// <summary>Over the application's own registrations, whose order is the order of the cards.</summary>
[Collection<HeadlessCollection>]
public sealed class SettingsPageViewModelTests
{
    private readonly HeadlessSession _session;

    public SettingsPageViewModelTests(HeadlessSession session) => _session = session;

    [Fact]
    public Task TheSections_AreInTheOrderOfThePage() => _session.RunAsync(
        shell =>
        {
            Assert.Equal(
                [
                    typeof(AppearanceSettingsViewModel),
                    typeof(ShellSettingsViewModel),
                    typeof(StorageSettingsViewModel),
                    typeof(ReminderSettingsViewModel),
                    typeof(AssistantSettingsViewModel),
                    typeof(AssistantSignInSettingsViewModel),
                    typeof(AssistantFileAccessSettingsViewModel),
                ],
                shell.Get<SettingsPageViewModel>().Sections.Select(section => section.GetType()));
            return Task.CompletedTask;
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task EverySection_IsDrawnByItsOwnView_FromTheTopDown() => _session.RunAsync(
        async shell =>
        {
            shell.Navigator.NavigateTo(AppPage.Settings);
            SettingsPageView page = await shell.FindAsync<SettingsPageView>();
            await shell.FindAsync<AssistantFileAccessSettingsView>();

            UserControl[] cards =
            [
                .. page.GetVisualDescendants().OfType<UserControl>()
                    .Where(view => view.DataContext is ISettingsSection && view.GetType().Namespace == typeof(AppearanceSettingsView).Namespace)
                    .OrderBy(view => view.TranslatePoint(default, page)?.Y),
            ];

            Assert.Equal(shell.Get<SettingsPageViewModel>().Sections, cards.Select(view => (ISettingsSection?)view.DataContext));
        },
        TestContext.Current.CancellationToken);
}
