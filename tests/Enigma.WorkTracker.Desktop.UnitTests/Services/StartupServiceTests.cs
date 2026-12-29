using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

[Collection<HeadlessCollection>]
public sealed class StartupServiceTests(HeadlessSession session)
{
    [Fact]
    public Task UnreadableSettings_AreToldOnce_AndTheStorageStillOpens() => session.RunAsync(
        async shell =>
        {
            RecordingFeedback feedback = new();
            FakeAppSettingsStore settings = new() { LoadFailure = new StorageException("The settings file could not be read: it is locked.") };
            StartupService startup = new(new InMemoryWorkTrackerStore(), shell.Get<IOverlayService>(), feedback, settings);

            Assert.True(await startup.RunAsync(TestContext.Current.CancellationToken));

            (string kind, string message) = Assert.Single(feedback.Shown);
            Assert.Equal("Error", kind);
            Assert.StartsWith("The settings file could not be read: it is locked. The default settings are in use", message, StringComparison.Ordinal);
            Assert.Empty(feedback.Exceptions);
        },
        TestContext.Current.CancellationToken);

    [Fact]
    public Task ReadableSettings_SayNothing() => session.RunAsync(
        async shell =>
        {
            RecordingFeedback feedback = new();
            StartupService startup = new(new InMemoryWorkTrackerStore(), shell.Get<IOverlayService>(), feedback, new FakeAppSettingsStore());

            Assert.True(await startup.RunAsync(TestContext.Current.CancellationToken));

            Assert.Empty(feedback.Shown);
        },
        TestContext.Current.CancellationToken);
}
