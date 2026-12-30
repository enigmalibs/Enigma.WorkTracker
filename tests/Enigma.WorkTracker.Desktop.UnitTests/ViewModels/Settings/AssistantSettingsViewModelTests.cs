using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Settings;

public sealed class AssistantSettingsViewModelTests
{
    private readonly FakeAppSettingsStore _settings = new();
    private readonly RecordingFeedback _feedback = new();
    private readonly FakePathPicker _picker = new();
    private readonly RecordingStatus _status;
    private readonly AssistantSettingsViewModel _section;

    public AssistantSettingsViewModelTests()
    {
        _status = new RecordingStatus(_settings);
        _section = new AssistantSettingsViewModel(_status, new UiSettings(_settings, new QueuedDispatcher()), _picker, _feedback);
    }

    [Fact]
    public void ATypedPath_IsSavedOnce_WhenItIsCommitted()
    {
        const string path = " /opt/claude ";
        for (int length = 1; length <= path.Length; length++)
        {
            _section.ExecutablePath = path[..length];
        }

        Assert.Equal(0, _settings.Saves);

        _section.CommitPathCommand.Execute(null);
        _section.CommitPathCommand.Execute(null);
        Assert.Equal((1, "/opt/claude"), (_settings.Saves, _settings.Current.Assistant.ClaudeExecutablePath));
    }

    [Fact]
    public void AnotherModel_IsSavedAtOnce_WithoutAPathStillBeingTyped()
    {
        _section.ExecutablePath = "/opt/cl";
        _section.SelectedModel = _section.Models.Single(option => option.Value == "haiku");

        Assert.Equal((1, "haiku", null), (_settings.Saves, _settings.Current.Assistant.Model, _settings.Current.Assistant.ClaudeExecutablePath));
    }

    [Fact]
    public async Task AChosenPath_IsSaved_BeforeClaudeCodeIsChecked()
    {
        _picker.Choice = "/opt/claude";
        await _section.BrowseCommand.ExecuteAsync(null);
        Assert.Equal("/opt/claude", _status.CheckedPath);

        await _section.AutoDetectCommand.ExecuteAsync(null);
        Assert.Null(_status.CheckedPath);
        Assert.Equal((2, 2), (_settings.Saves, _status.Checks));
    }

    [Fact]
    public void AFailedSave_IsShown()
    {
        _settings.SaveFailure = new IOException("disk full");

        _section.ExecutablePath = "/opt/claude";
        _section.CommitPathCommand.Execute(null);

        Assert.Equal([_settings.SaveFailure], _feedback.Exceptions);
    }

    /// <summary>Notes the path saved when Claude Code is checked.</summary>
    private sealed class RecordingStatus(IAppSettingsStore settings) : IClaudeCliStatusService
    {
        public int Checks { get; private set; }

        public string? CheckedPath { get; private set; }

        public Task<ClaudeCliStatus> GetStatusAsync(CancellationToken cancellationToken = default)
        {
            Checks++;
            CheckedPath = settings.Current.Assistant.ClaudeExecutablePath;
            return Task.FromResult(new ClaudeCliStatus(false, null, null, AssistantAuthentication.Subscription, false, null, null, null, null));
        }
    }
}
