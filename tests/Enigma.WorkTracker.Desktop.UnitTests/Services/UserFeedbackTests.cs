using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

[Collection<HeadlessCollection>]
public sealed class UserFeedbackTests(HeadlessSession session)
{
    [Fact]
    public Task AnObservedFailure_IsShownInTheWindow_AndLoggedOnce() => session.RunAsync(
        async shell =>
        {
            RecordingLogger<UserFeedback> log = new();
            UserFeedback feedback = new(shell.Get<MessageBar>(), shell.Get<IContentDialogService>(), shell.Get<IOverlayService>(), log);
            InvalidOperationException failure = new("bad state");

            Task.FromException(failure).Observe(feedback, "The projects could not be loaded");

            await shell.WaitAsync(
                () => shell.Window.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text == "The projects could not be loaded. The application's log has the details."),
                "the message");
            (LogLevel level, string _, Exception? logged) = Assert.Single(log.Entries);
            Assert.Equal((LogLevel.Error, failure), (level, logged));
        },
        TestContext.Current.CancellationToken);
}
