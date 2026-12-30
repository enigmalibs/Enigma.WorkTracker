using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.WorkTracker.Desktop.Controls;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Controls;

[Collection<HeadlessCollection>]
public sealed class IconLabelTests
{
    private readonly HeadlessSession _session;

    public IconLabelTests(HeadlessSession session) => _session = session;

    [Fact]
    public Task AButton_IsReadAsItsLabel() => _session.RunAsync(
        async shell =>
        {
            shell.Navigator.NavigateTo(AppPage.Projects);
            ProjectsPageView page = await shell.FindAsync<ProjectsPageView>(view => view.GetVisualDescendants().OfType<IconLabel>().Any(label => label.Text == "New topic"));

            string?[] names =
            [
                .. page.GetVisualDescendants().OfType<Button>()
                    .Where(button => button.Content is IconLabel && button.IsEffectivelyVisible)
                    .Select(button => ControlAutomationPeer.CreatePeerForElement(button).GetName()),
            ];

            Assert.Equal(["New project", "Import", "Export", "New topic"], names);
        },
        TestContext.Current.CancellationToken);
}
