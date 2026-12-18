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
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// The task editor page: the form of one task with Save, Cancel and Delete. It is loaded before the navigation
/// (<see cref="LoadAsync"/>), one per opening, and returns to the page it was opened from.
/// </summary>
public sealed class TaskEditorPageViewModel : ObservableObject, INavigationViewModel
{
    private readonly ITaskService _tasks;
    private readonly IPageNavigator _navigator;
    private readonly IUserFeedback _feedback;
    private TaskEditorRequest? _request;
    private string _originalTitle = string.Empty;
    private bool _isDirty;
    private bool _closing;

    public TaskEditorPageViewModel(TaskEditorViewModel form, ITaskService tasks, IPageNavigator navigator, IUserFeedback feedback)
    {
        Form = form;
        _tasks = tasks;
        _navigator = navigator;
        _feedback = feedback;

        SaveCommand = new AsyncRelayCommand(OnSaveAsync, () => _request is not null && Form.IsValid);
        CancelCommand = new RelayCommand(Close);
        DeleteCommand = new AsyncRelayCommand(OnDeleteAsync, () => IsExisting);
    }

    /// <summary>The task's values, validated as they are typed.</summary>
    public TaskEditorViewModel Form { get; }

    /// <summary>"New task" or "Edit task".</summary>
    public string PageTitle { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>"Create" or "Save".</summary>
    public string SaveText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary><see langword="true"/> when an existing task is edited.</summary>
    public bool IsExisting { get; private set => SetProperty(ref field, value); }

    public AsyncRelayCommand SaveCommand { get; }

    /// <summary>Leaves the page; changes that were not saved are confirmed first.</summary>
    public RelayCommand CancelCommand { get; }

    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>
    /// Loads the task, or starts a new one, before the page is shown. Reports why and returns
    /// <see langword="false"/> when the task cannot be opened. Never navigates.
    /// </summary>
    public async Task<bool> LoadAsync(TaskEditorRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        try
        {
            TaskItem? existing = null;
            if (request.TaskId is { } taskId)
            {
                existing = await _tasks.GetAsync(taskId, cancellationToken);
                if (existing is null)
                {
                    _feedback.Error("The task no longer exists.");
                    return false;
                }
            }

            await Form.InitializeAsync(existing, request.TopicId, cancellationToken);

            _request = request;
            IsExisting = existing is not null;
            PageTitle = IsExisting ? "Edit task" : "New task";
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
            _feedback.Error($"The task could not be opened: {exception.Message}", exception);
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

        return _feedback.ConfirmAsync("Discard changes", "This task has changes that were not saved. Leave without saving?", "Discard");
    }

    private void OnFormPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TaskEditorViewModel.Error) or nameof(TaskEditorViewModel.HasError):
                break;
            case nameof(TaskEditorViewModel.IsValid):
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
            if (request.TaskId is { } taskId)
            {
                await _tasks.UpdateAsync(taskId, Form.ToDraft());
            }
            else
            {
                await _tasks.CreateAsync(Form.ToDraft());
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
            _feedback.Error($"The task could not be saved: {exception.Message}", exception);
            return;
        }

        _closing = true;
        Close();
    }

    private async Task OnDeleteAsync()
    {
        if (_request is not { TaskId: { } taskId }
            || !await _feedback.ConfirmAsync("Delete task", $"Delete task \"{_originalTitle}\"? This cannot be undone.", "Delete"))
        {
            return;
        }

        try
        {
            await _tasks.DeleteAsync(taskId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The task could not be deleted: {exception.Message}", exception);
            return;
        }

        _closing = true;
        Close();
    }

    private void Close()
    {
        if (_request is { } request)
        {
            _navigator.ReturnFromEditor(request.Origin, request.TopicId);
        }
    }
}
