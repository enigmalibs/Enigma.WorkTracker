using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>
/// Claude Code's state, the model and the executable. Changes are saved at once and used from the next message.
/// </summary>
public sealed class AssistantSettingsViewModel : ObservableObject
{
    internal const string NotInstalledText = "Claude Code was not found. Install it, then press Refresh.";
    internal const string SignedOutText = "Claude Code is installed but not signed in. Open a terminal, run \"claude\", then \"/login\" and choose your Claude subscription.";
    internal const string OtherLoginText = $"Claude Code is signed in with an API key or another provider. {ProductInformation.DisplayName} expects the Claude subscription login.";

    private readonly IClaudeCliStatusService _status;
    private readonly IAppSettingsStore _settings;
    private readonly IFileDialogService _files;
    private readonly IUserFeedback _feedback;
    private bool _loading;

    public AssistantSettingsViewModel(IClaudeCliStatusService status, IAppSettingsStore settings, IFileDialogService files, IUserFeedback feedback)
    {
        _status = status;
        _settings = settings;
        _files = files;
        _feedback = feedback;

        AssistantSettings current = settings.Current.Assistant;
        List<EditorOption<string>> models =
        [
            new(string.Empty, "Claude Code default"),
            new("opus", "Opus"),
            new("sonnet", "Sonnet"),
            new("haiku", "Haiku"),
            new("fable", "Fable"),
        ];
        if (!models.Any(option => option.Value == current.Model))
        {
            // A model set by hand in settings.json stays selectable.
            models.Add(new EditorOption<string>(current.Model, current.Model));
        }

        Models = models;
        _loading = true;
        SelectedModel = models.First(option => option.Value == current.Model);
        ExecutablePath = current.ClaudeExecutablePath ?? string.Empty;
        _loading = false;

        RefreshStatusCommand = new AsyncRelayCommand(OnRefreshStatusAsync);
        BrowseCommand = new AsyncRelayCommand(OnBrowseAsync);
        AutoDetectCommand = new AsyncRelayCommand(OnAutoDetectAsync);
    }

    public IReadOnlyList<EditorOption<string>> Models { get; }

    public EditorOption<string>? SelectedModel
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && !_loading && value is not null)
            {
                _ = SaveAsync(_settings.Current.Assistant with { Model = value.Value });
            }
        }
    }

    /// <summary>Empty = auto-detect.</summary>
    public string ExecutablePath
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && !_loading)
            {
                string trimmed = value.Trim();
                _ = SaveAsync(_settings.Current.Assistant with { ClaudeExecutablePath = trimmed.Length == 0 ? null : trimmed });
            }
        }
    } = string.Empty;

    public string SummaryText { get; private set => SetProperty(ref field, value); } = "Press Refresh to check Claude Code.";

    public bool IsReady { get; private set => SetProperty(ref field, value); }

    public string? ProblemText
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasProblem));
            }
        }
    }

    public bool HasProblem => ProblemText is not null;

    public string ExecutableText { get; private set => SetProperty(ref field, value); } = string.Empty;

    public string VersionText { get; private set => SetProperty(ref field, value); } = string.Empty;

    public AsyncRelayCommand RefreshStatusCommand { get; }

    public AsyncRelayCommand BrowseCommand { get; }

    public AsyncRelayCommand AutoDetectCommand { get; }

    private async Task OnRefreshStatusAsync()
    {
        SummaryText = "Checking Claude Code…";
        try
        {
            Show(await _status.GetStatusAsync());
        }
        catch (Exception exception)
        {
            SummaryText = "Claude Code could not be checked.";
            _feedback.Error($"Claude Code could not be checked: {exception.Message}", exception);
        }
    }

    private void Show(ClaudeCliStatus status)
    {
        ExecutableText = status.ExecutablePath is { } path ? $"Executable: {path}" : "Executable: not found";
        VersionText = status.Version is { } version ? $"Version: {version}" : string.Empty;
        IsReady = status.IsLoggedIn && status.AuthMethod == "claude.ai";
        ProblemText = status.Problem;
        SummaryText = status switch
        {
            { IsInstalled: false } => NotInstalledText,
            { IsLoggedIn: true, AuthMethod: "claude.ai" } => status.SubscriptionType is { Length: > 0 } type
                ? $"Signed in with your Claude subscription ({type})."
                : "Signed in with your Claude subscription.",
            { IsLoggedIn: true } => OtherLoginText,
            { Problem: not null } => "The state of Claude Code could not be read.",
            _ => SignedOutText,
        };
    }

    private async Task OnBrowseAsync()
    {
        IEnumerable<string> picked = await _files.ShowOpenFileDialogAsync(
            title: "Choose the Claude Code executable",
            fileTypeFilter: OperatingSystem.IsWindows() ? [new FilePickerFileType("Programs") { Patterns = ["*.exe"] }] : null);
        if (picked.FirstOrDefault() is { } path)
        {
            ExecutablePath = path;
            await OnRefreshStatusAsync();
        }
    }

    private async Task OnAutoDetectAsync()
    {
        ExecutablePath = string.Empty;
        await OnRefreshStatusAsync();
    }

    private async Task SaveAsync(AssistantSettings updated)
    {
        if (updated == _settings.Current.Assistant)
        {
            return;
        }

        try
        {
            await _settings.SaveAsync(_settings.Current with { Assistant = updated });
        }
        catch (Exception exception)
        {
            _feedback.Error($"The assistant settings could not be saved: {exception.Message}", exception);
        }
    }
}
