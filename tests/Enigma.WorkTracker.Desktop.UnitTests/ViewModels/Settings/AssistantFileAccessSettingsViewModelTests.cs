using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Settings;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Settings;

public sealed class AssistantFileAccessSettingsViewModelTests
{
    private readonly FakeAppSettingsStore _settings = new();
    private readonly RecordingFeedback _feedback = new();
    private readonly RecordingFolderLauncher _folders = new();
    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-access-tests"));
    private readonly AssistantFileAccessSettingsViewModel _section;

    public AssistantFileAccessSettingsViewModelTests()
        => _section = new AssistantFileAccessSettingsViewModel(_settings, _feedback, _paths, _folders);

    private AssistantFileAccess Saved => _settings.Current.Assistant.FileAccess;

    private void Choose(AssistantFileAccess access) => _section.SelectedOption = _section.Options.Single(option => option.Value == access);

    [Fact]
    public void Off_IsTheStart() => Assert.Equal(AssistantFileAccess.None, _section.SelectedOption?.Value);

    [Fact]
    public void TheAppFolder_IsSavedAtOnce()
    {
        Choose(AssistantFileAccess.AppDirectory);

        Assert.Equal(AssistantFileAccess.AppDirectory, Saved);
        Assert.Empty(_feedback.Confirmations);
    }

    [Fact]
    public void Unlimited_IsSaved_OnceConfirmed()
    {
        _feedback.Confirms = true;

        Choose(AssistantFileAccess.Unlimited);

        Assert.Equal([AssistantFileAccessSettingsViewModel.UnlimitedTitle], _feedback.Confirmations);
        Assert.DoesNotContain("Windows", AssistantFileAccessSettingsViewModel.UnlimitedMessage, StringComparison.Ordinal);
        Assert.Equal(AssistantFileAccess.Unlimited, Saved);
        Assert.True(_section.IsUnlimited);
    }

    [Fact]
    public void Unlimited_Refused_GoesBackToTheLevelInUse()
    {
        Choose(AssistantFileAccess.AppDirectory);
        List<string?> changed = [];
        _section.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Choose(AssistantFileAccess.Unlimited);

        Assert.Equal(AssistantFileAccess.AppDirectory, _section.SelectedOption?.Value);
        Assert.False(_section.IsUnlimited);
        Assert.Equal(AssistantFileAccess.AppDirectory, Saved);
        Assert.Equal(1, _settings.Saves);
        Assert.Equal(2, changed.Count(name => name == nameof(_section.SelectedOption)));
    }

    [Fact]
    public void AFailedSave_IsShown()
    {
        _settings.SaveFailure = new IOException("disk full");

        Choose(AssistantFileAccess.AppDirectory);

        Assert.Equal([_settings.SaveFailure], _feedback.Exceptions);
        Assert.Equal(AssistantFileAccess.None, Saved);
    }

    [Fact]
    public void TheFolder_IsOpened_OrItsFailureShown()
    {
        _section.OpenFilesFolderCommand.Execute(null);
        Assert.Equal([_paths.FilesDirectory], _folders.Opened);

        _folders.Failure = new Win32Exception(2);
        _section.OpenFilesFolderCommand.Execute(null);
        Assert.Equal([_folders.Failure], _feedback.Exceptions);
    }

    private sealed class RecordingFolderLauncher : IFolderLauncher
    {
        public List<string> Opened { get; } = [];

        public Win32Exception? Failure { get; set; }

        public void Open(string path)
        {
            if (Failure is { } failure)
            {
                throw failure;
            }

            Opened.Add(path);
        }
    }
}
