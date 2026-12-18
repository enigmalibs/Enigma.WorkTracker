using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>
/// What the assistant may do with files. A change is saved at once and used from the next message; choosing
/// unlimited access asks for a confirmation first, and a refusal keeps the previous level.
/// </summary>
public sealed class AssistantFileAccessSettingsViewModel : ObservableObject
{
    internal const string UnlimitedTitle = "Turn on unlimited file access";
    internal const string UnlimitedMessage = "The assistant will be able to run any command and read, change or delete any file your Windows account can, without asking. Text in your notes or in files could steer it. Use it only when you need it.";

    private readonly IAppSettingsStore _settings;
    private readonly IUserFeedback _feedback;
    private readonly IFolderLauncher _folders;
    private bool _loading;

    public AssistantFileAccessSettingsViewModel(IAppSettingsStore settings, IUserFeedback feedback, IAppPaths paths, IFolderLauncher folders)
    {
        _settings = settings;
        _feedback = feedback;
        _folders = folders;

        FilesDirectory = paths.FilesDirectory;
        Options =
        [
            new(AssistantFileAccess.None, "Off — WorkTracker data only"),
            new(AssistantFileAccess.AppDirectory, "App folder — create files in the WorkTracker folder"),
            new(AssistantFileAccess.Unlimited, "Unlimited — run commands and write anywhere"),
        ];

        _loading = true;
        SelectedOption = Find(settings.Current.Assistant.FileAccess);
        _loading = false;

        OpenFilesFolderCommand = new RelayCommand(OnOpenFilesFolder);
    }

    public IReadOnlyList<EditorOption<AssistantFileAccess>> Options { get; }

    public EditorOption<AssistantFileAccess>? SelectedOption
    {
        get;
        set
        {
            EditorOption<AssistantFileAccess>? previous = field;
            if (!SetProperty(ref field, value))
            {
                return;
            }

            OnPropertyChanged(nameof(Description));
            OnPropertyChanged(nameof(IsUnlimited));
            if (_loading || value is null)
            {
                return;
            }

            _ = value.Value == AssistantFileAccess.Unlimited
                ? ConfirmUnlimitedAsync(previous)
                : SaveAsync(value.Value);
        }
    }

    public string Description => SelectedOption?.Value switch
    {
        AssistantFileAccess.AppDirectory => "The assistant can read, create and edit files in the Enigma Work Tracker folder, for example HTML or PDF reports. It has no shell and cannot change your data, settings or logs directly.",
        AssistantFileAccess.Unlimited => "The assistant can run commands and read, change or delete any file your account can reach, without asking you. It is told to ask before risky changes, but nothing enforces it.",
        _ => "The assistant works on your projects, topics, tasks and follow-ups only; it cannot read or write files.",
    };

    public bool IsUnlimited => SelectedOption?.Value == AssistantFileAccess.Unlimited;

    /// <summary>Where the assistant saves the files it creates, unless told otherwise.</summary>
    public string FilesDirectory { get; }

    public RelayCommand OpenFilesFolderCommand { get; }

    private EditorOption<AssistantFileAccess> Find(AssistantFileAccess access)
        => Options.FirstOrDefault(option => option.Value == access) ?? Options[0];

    private async Task ConfirmUnlimitedAsync(EditorOption<AssistantFileAccess>? previous)
    {
        bool confirmed = await _feedback.ConfirmAsync(UnlimitedTitle, UnlimitedMessage, "Turn on");
        if (confirmed)
        {
            await SaveAsync(AssistantFileAccess.Unlimited);
            return;
        }

        // Back to the level still saved: nothing was written yet.
        _loading = true;
        SelectedOption = previous ?? Find(_settings.Current.Assistant.FileAccess);
        _loading = false;
    }

    private async Task SaveAsync(AssistantFileAccess access)
    {
        AssistantSettings current = _settings.Current.Assistant;
        if (current.FileAccess == access)
        {
            return;
        }

        try
        {
            await _settings.SaveAsync(_settings.Current with { Assistant = current with { FileAccess = access } });
        }
        catch (Exception exception)
        {
            _feedback.Error($"The assistant settings could not be saved: {exception.Message}", exception);
        }
    }

    private void OnOpenFilesFolder()
    {
        try
        {
            _folders.Open(FilesDirectory);
        }
        catch (Exception exception)
        {
            _feedback.Error($"The folder could not be opened: {exception.Message}", exception);
        }
    }
}
