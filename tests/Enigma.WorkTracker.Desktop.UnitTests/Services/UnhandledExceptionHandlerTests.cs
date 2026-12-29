using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

[Collection<HeadlessCollection>]
public sealed class UnhandledExceptionHandlerTests(HeadlessSession session)
{
    private readonly RecordingFeedback _feedback = new();
    private readonly RecordingLogger<UnhandledExceptionHandler> _log = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.Zero));

    private UnhandledExceptionHandler Create(bool isShellOpen = true)
    {
        UnhandledExceptionHandler handler = new(_feedback, _time, _log);
        if (isShellOpen)
        {
            handler.OnShellOpened();
        }

        return handler;
    }

    [Fact]
    public void AFailedAction_IsLoggedAndShown_AndTheApplicationGoesOn()
    {
        InvalidOperationException failure = new("bad state");

        Assert.True(Create().HandleUiException(failure));

        Assert.Equal((LogLevel.Critical, failure), (Assert.Single(_log.Entries).Level, _log.Entries[0].Exception));
        Assert.Equal([("Error", UnhandledExceptionHandler.Message)], _feedback.Shown);
    }

    [Fact]
    public void AFailedStart_EndsTheApplication_AfterALogEntry()
    {
        Assert.False(Create(isShellOpen: false).HandleUiException(new InvalidOperationException("bad state")));

        Assert.Equal(LogLevel.Critical, Assert.Single(_log.Entries).Level);
        Assert.Empty(_feedback.Shown);
    }

    [Fact]
    public void AnUnreliableProcess_Ends()
    {
        Assert.False(Create().HandleUiException(new OutOfMemoryException()));

        Assert.Equal(LogLevel.Critical, Assert.Single(_log.Entries).Level);
    }

    [Fact]
    public void ARepeatedFailure_IsLoggedEachTime_AndShownOnce()
    {
        UnhandledExceptionHandler handler = Create();

        handler.HandleUiException(new InvalidOperationException("one"));
        handler.HandleUiException(new InvalidOperationException("two"));
        _time.Advance(UnhandledExceptionHandler.QuietPeriod);
        handler.HandleUiException(new InvalidOperationException("three"));

        Assert.Equal(3, _log.Entries.Count);
        Assert.Equal(2, _feedback.Shown.Count);
    }

    [Fact]
    public void ATaskNobodyAwaited_IsLoggedAndShown()
    {
        AggregateException failure = new(new InvalidOperationException("lost"));

        Create().HandleTaskException(failure);

        Assert.Equal((LogLevel.Critical, failure), (Assert.Single(_log.Entries).Level, _log.Entries[0].Exception));
        Assert.Single(_feedback.Shown);
    }

    /// <summary>The path a command takes: the toolkit rethrows its exception on the UI thread.</summary>
    [Fact]
    public Task ACommandThatThrows_LeavesTheWindowUp_WithAMessage() => session.RunAsync(
        async shell =>
        {
            UnhandledExceptionHandler handler = shell.Get<UnhandledExceptionHandler>();
            handler.Attach();
            handler.OnShellOpened();
            AsyncRelayCommand command = new(async () =>
            {
                await Task.Yield();
                throw new InvalidOperationException("bad state");
            });

            command.Execute(null);

            await shell.WaitAsync(
                () => shell.Window.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text == UnhandledExceptionHandler.Message),
                "the message");
            Assert.True(shell.Window.IsVisible);
        },
        TestContext.Current.CancellationToken);
}
