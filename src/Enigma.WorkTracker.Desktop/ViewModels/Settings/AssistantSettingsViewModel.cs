using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Assistant.Cli;
using Enigma.WorkTracker.Core.Diagnostics;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Settings;

/// <summary>
/// Claude Code's state for the chosen sign-in, the model and the executable. Another model is saved at once, a
/// typed path when its box is left; both are used from the next message.
/// </summary>
public sealed class AssistantSettingsViewModel : ObservableObject, ISettingsSection
{
    internal const string NotInstalledText = "Claude Code was not found. Install it, then press Refresh.";
    internal const string SignedOutText = "Claude Code is installed but not signed in. Open a terminal, run \"claude\", then \"/login\" and choose your Claude subscription. Or choose the API key under Assistant sign-in.";
    internal const string OtherLoginText = "Claude Code is signed in with something else than a Claude subscription. Sign in with your subscription, or choose the API key under Assistant sign-in.";
    internal const string ApiKeyReadyText = "Ready: the assistant uses your Anthropic API key.";

    private const string SaveFailed = "The assistant settings could not be saved";

    private readonly IClaudeCliStatusService _status;
    private readonly UiSettings _settings;
    private readonly IPathPicker _picker;
    private readonly IUserFeedback _feedback;
    private bool _loading;
    private bool _refreshAgain;
    private (AssistantAuthentication Authentication, string? ApiKey) _signIn;

    public AssistantSettingsViewModel(IClaudeCliStatusService status, UiSettings settings, IPathPicker picker, IUserFeedback feedback)
    {
        _status = status;
        _settings = settings;
        _picker = picker;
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
        _loading = false;
        ExecutablePath = current.ClaudeExecutablePath ?? string.Empty;

        RefreshStatusCommand = new AsyncRelayCommand(OnRefreshStatusAsync);
        BrowseCommand = new AsyncRelayCommand(OnBrowseAsync);
        AutoDetectCommand = new AsyncRelayCommand(OnAutoDetectAsync);
        CommitPathCommand = new RelayCommand(OnCommitPath);

        _signIn = (current.Authentication, current.ApiKey);
        settings.Changed += OnSettingsChanged;
    }

    public IReadOnlyList<EditorOption<string>> Models { get; }

    public EditorOption<string>? SelectedModel
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && !_loading && value is not null)
            {
                SaveAsync(_settings.Current.Assistant with { Model = value.Value }).Observe(_feedback, SaveFailed);
            }
        }
    }

    /// <summary>Empty = auto-detect. As typed: <see cref="CommitPathCommand"/> saves it.</summary>
    public string ExecutablePath { get; set => SetProperty(ref field, value); } = string.Empty;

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

    /// <summary>Saves the typed path: its box was left, or Enter was pressed in it.</summary>
    public RelayCommand CommitPathCommand { get; }

    public Task CommitAsync()
    {
        string trimmed = ExecutablePath.Trim();
        return SaveAsync(_settings.Current.Assistant with { ClaudeExecutablePath = trimmed.Length == 0 ? null : trimmed });
    }

    // A status shown for one sign-in says nothing of the other, so it is checked again when the sign-in or its
    // key changes.
    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        AssistantSettings current = _settings.Current.Assistant;
        (AssistantAuthentication Authentication, string? ApiKey) signIn = (current.Authentication, current.ApiKey);
        if (signIn == _signIn)
        {
            return;
        }

        _signIn = signIn;
        if (RefreshStatusCommand.IsRunning)
        {
            // The running check may have read the previous sign-in: it runs once more when it ends.
            _refreshAgain = true;
        }
        else
        {
            RefreshStatusCommand.Execute(null);
        }
    }

    private async Task OnRefreshStatusAsync()
    {
        do
        {
            _refreshAgain = false;
            SummaryText = "Checking Claude Code…";
            try
            {
                Show(await _status.GetStatusAsync());
            }
            catch (Exception exception)
            {
                SummaryText = "Claude Code could not be checked.";
                _feedback.Error("Claude Code could not be checked", exception);
            }
        }
        while (_refreshAgain);
    }

    private void Show(ClaudeCliStatus status)
    {
        ExecutableText = status.ExecutablePath is { } path ? $"Executable: {path}" : "Executable: not found";
        VersionText = status.Version is { } version ? $"Version: {version}" : string.Empty;
        IsReady = status.IsReady;
        ProblemText = status.Problem;
        SummaryText = Summarize(status);
    }

    internal static string Summarize(ClaudeCliStatus status) => status switch
    {
        { IsInstalled: false } => NotInstalledText,
        { IsReady: true, Authentication: AssistantAuthentication.ApiKey } => ApiKeyReadyText,
        { IsReady: true } => status.SubscriptionType is { Length: > 0 } type
            ? $"Signed in with your Claude subscription ({type})."
            : "Signed in with your Claude subscription.",

        // What the chosen sign-in lacks: no API key saved, or one that cannot be read.
        { SignInProblem: { } signInProblem } => signInProblem,
        { IsLoggedIn: true } => OtherLoginText,
        { Problem: not null } => "The state of Claude Code could not be read.",
        _ => SignedOutText,
    };

    private async Task OnBrowseAsync()
    {
        if (await _picker.PickClaudeExecutableAsync() is { } path)
        {
            await UseAsync(path);
        }
    }

    private Task OnAutoDetectAsync() => UseAsync(string.Empty);

    private async Task UseAsync(string path)
    {
        ExecutablePath = path;
        try
        {
            // Before the check, which reads the saved path.
            await CommitAsync();
        }
        catch (Exception exception)
        {
            _feedback.Error(SaveFailed, exception);
        }

        await OnRefreshStatusAsync();
    }

    private void OnCommitPath() => CommitAsync().Observe(_feedback, SaveFailed);

    private Task SaveAsync(AssistantSettings updated)
        => updated == _settings.Current.Assistant ? Task.CompletedTask : _settings.SaveAsync(_settings.Current with { Assistant = updated });
}
