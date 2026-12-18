using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.FollowUps;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// The follow-up editor page: the form of one follow-up with Save, Cancel and Delete. It is loaded before the
/// navigation (<see cref="LoadAsync"/>), one per opening, and returns to the topic page it was opened from.
/// </summary>
public sealed class FollowUpEditorPageViewModel : ObservableObject, INavigationViewModel
{
    private readonly IFollowUpService _followUps;
    private readonly IPageNavigator _navigator;
    private readonly IUserFeedback _feedback;
    private FollowUpEditorRequest? _request;
    private string _originalTitle = string.Empty;
    private bool _isDirty;
    private bool _closing;

    public FollowUpEditorPageViewModel(FollowUpEditorViewModel form, IFollowUpService followUps, IPageNavigator navigator, IUserFeedback feedback)
    {
        Form = form;
        _followUps = followUps;
        _navigator = navigator;
        _feedback = feedback;

        SaveCommand = new AsyncRelayCommand(OnSaveAsync, () => _request is not null && Form.IsValid);
        CancelCommand = new RelayCommand(Close);
        DeleteCommand = new AsyncRelayCommand(OnDeleteAsync, () => IsExisting);
    }

    /// <summary>The follow-up's values, validated as they are typed.</summary>
    public FollowUpEditorViewModel Form { get; }

    /// <summary>"New follow-up" or "Edit follow-up".</summary>
    public string PageTitle { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>"Create" or "Save".</summary>
    public string SaveText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary><see langword="true"/> when an existing follow-up is edited.</summary>
    public bool IsExisting { get; private set => SetProperty(ref field, value); }

    public AsyncRelayCommand SaveCommand { get; }

    /// <summary>Leaves the page; changes that were not saved are confirmed first.</summary>
    public RelayCommand CancelCommand { get; }

    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>
    /// Loads the follow-up, or starts a new one, before the page is shown. Reports why and returns
    /// <see langword="false"/> when the follow-up cannot be opened. Never navigates.
    /// </summary>
    public async Task<bool> LoadAsync(FollowUpEditorRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        try
        {
            FollowUp? existing = null;
            if (request.FollowUpId is { } followUpId)
            {
                existing = await _followUps.GetAsync(followUpId, cancellationToken);
                if (existing is null)
                {
                    _feedback.Error("The follow-up no longer exists.");
                    return false;
                }
            }

            await Form.InitializeAsync(existing, request.TopicId, cancellationToken);

            _request = request;
            IsExisting = existing is not null;
            PageTitle = IsExisting ? "Edit follow-up" : "New follow-up";
            SaveText = IsExisting ? "Save" : "Create";
            _originalTitle = existing?.Title ?? string.Empty;

            // Only now: loading the values is not an edit.
            Form.PropertyChanged += OnFormPropertyChanged;
            SaveCommand.NotifyCanExecuteChanged();
            DeleteCommand.NotifyCanExecuteChanged();
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The follow-up could not be opened: {exception.Message}", exception);
            return false;
        }
    }

    public Task OnAppearingAsync(object? parameter = null) => Task.CompletedTask;

    public Task<bool> OnDisappearingAsync()
    {
        if (_closing || !_isDirty)
        {
            return Task.FromResult(true);
        }

        return _feedback.ConfirmAsync("Discard changes", "This follow-up has changes that were not saved. Leave without saving?", "Discard");
    }

    private void OnFormPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(FollowUpEditorViewModel.Error) or nameof(FollowUpEditorViewModel.HasError):
                break;
            case nameof(FollowUpEditorViewModel.IsValid):
                SaveCommand.NotifyCanExecuteChanged();
                break;
            default:
                _isDirty = true;
                break;
        }
    }

    private async Task OnSaveAsync()
    {
        if (_request is not { } request)
        {
            return;
        }

        Form.Error = null;
        try
        {
            if (request.FollowUpId is { } followUpId)
            {
                await _followUps.UpdateAsync(followUpId, Form.ToDraft());
            }
            else
            {
                await _followUps.CreateAsync(Form.ToDraft());
            }
        }
        catch (DomainValidationException exception)
        {
            // The page stays with the values and the reason.
            Form.Error = exception.Message;
            return;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The follow-up could not be saved: {exception.Message}", exception);
            return;
        }

        _closing = true;
        Close();
    }

    private async Task OnDeleteAsync()
    {
        if (_request is not { FollowUpId: { } followUpId }
            || !await _feedback.ConfirmAsync("Delete follow-up", $"Delete follow-up \"{_originalTitle}\"? This cannot be undone.", "Delete"))
        {
            return;
        }

        try
        {
            await _followUps.DeleteAsync(followUpId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The follow-up could not be deleted: {exception.Message}", exception);
            return;
        }

        _closing = true;
        Close();
    }

    private void Close()
    {
        if (_request is { } request)
        {
            _navigator.ReturnFromEditor(EditorOrigin.Topic, request.TopicId);
        }
    }
}
