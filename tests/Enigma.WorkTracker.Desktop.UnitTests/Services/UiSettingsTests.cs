using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

public sealed class UiSettingsTests
{
    [Fact]
    public async Task ASave_IsRaisedOnTheUiThread()
    {
        FakeAppSettingsStore store = new();
        QueuedDispatcher dispatcher = new();
        UiSettings settings = new(store, dispatcher);
        int raised = 0;
        settings.Changed += (_, _) => raised++;
        AppSettings saved = new();

        await settings.SaveAsync(saved, TestContext.Current.CancellationToken);
        Assert.Same(saved, settings.Current);
        Assert.Equal(0, raised);

        dispatcher.Run();
        Assert.Equal(1, raised);
    }
}
