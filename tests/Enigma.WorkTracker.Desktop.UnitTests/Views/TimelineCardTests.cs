using System.Threading.Tasks;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Input;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.FollowUps;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

/// <summary>The cards of the timeline are the library's own: the mouse buttons are told apart by the library.</summary>
[Collection<HeadlessCollection>]
public sealed class TimelineCardTests(HeadlessSession session)
{
    [Theory]
    [InlineData(MouseButton.Left, true, false)]
    [InlineData(MouseButton.Right, false, true)]
    public Task APress_TogglesTheCard_OrOpensItsMenu(MouseButton button, bool toggles, bool opensMenu) => session.RunAsync(
        async shell =>
        {
            shell.Navigator.OpenTopic(shell.TopicId);
            SettingsCardExpander card = await shell.FindAsync<SettingsCardExpander>(
                candidate => candidate is { DataContext: FollowUpCardViewModel, IsEffectivelyVisible: true, Bounds.Height: > 0 });
            Assert.False(card.IsExpanded);
            Point? header = card.TranslatePoint(new Point(card.Bounds.Width / 2, 20), shell.Window);
            Assert.NotNull(header);

            shell.Window.MouseDown(header.Value, button);
            shell.Window.MouseUp(header.Value, button);

            Assert.Equal((toggles, opensMenu), (card.IsExpanded, card.ContextMenu?.IsOpen));
            card.ContextMenu?.Close();
        },
        TestContext.Current.CancellationToken);
}
