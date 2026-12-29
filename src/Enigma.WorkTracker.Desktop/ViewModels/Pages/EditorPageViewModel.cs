using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// A page that edits one item of a topic: its form with Save, Cancel and Delete. It is loaded before the
/// navigation, one per opening, and returns to the page it was opened from. A subclass supplies the service calls.
/// </summary>
/// <typeparam name="TForm">The form of the item.</typeparam>
/// <typeparam name="TItem">The stored item.</typeparam>
public abstract class EditorPageViewModel<TForm, TItem> : ObservableObject, INavigationViewModel, IEditorPage
    where TForm : class, IEditorForm
    where TItem : class
{
    private readonly string _noun;
    private readonly IPageNavigator _navigator;
    private readonly IUserFeedback _feedback;
    private Target? _target;
    private string _originalTitle = string.Empty;
    private bool _isDirty;
    private bool _closing;

    /// <param name="form">The form, not loaded yet.</param>
    /// <param name="noun">What the texts call the item: "task".</param>
    /// <param name="navigator">Goes back to the page the editor was opened from.</param>
    /// <param name="feedback">Shows the failures and asks for the confirmations.</param>
    protected EditorPageViewModel(TForm form, string noun, IPageNavigator navigator, IUserFeedback feedback)
    {
        Form = form;
        _noun = noun;
        _navigator = navigator;
        _feedback = feedback;

        SaveCommand = new AsyncRelayCommand(OnSaveAsync, () => _target is not null && Form.IsValid);
        CancelCommand = new RelayCommand(Close);
        DeleteCommand = new AsyncRelayCommand(OnDeleteAsync, () => IsExisting);
    }

    /// <summary>The item's values, validated as they are typed.</summary>
    public TForm Form { get; }

    IEditorForm IEditorPage.Form => Form;

    /// <summary>"New task" or "Edit task".</summary>
    public string PageTitle { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>"Create" or "Save".</summary>
    public string SaveText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary><see langword="true"/> when an existing item is edited.</summary>
    public bool IsExisting { get; private set => SetProperty(ref field, value); }

    public AsyncRelayCommand SaveCommand { get; }

    /// <summary>Leaves the page; changes that were not saved are confirmed first.</summary>
    public RelayCommand CancelCommand { get; }

    public AsyncRelayCommand DeleteCommand { get; }

    public Task OnAppearingAsync(object? parameter = null) => Task.CompletedTask;

    public Task<bool> OnDisappearingAsync()
    {
        if (_closing || !_isDirty)
        {
            return Task.FromResult(true);
        }

        return _feedback.ConfirmAsync("Discard changes", $"This {_noun} has changes that were not saved. Leave without saving?", "Discard");
    }

    /// <summary>
    /// Loads the item <paramref name="itemId"/>, or starts a new one when it is <see langword="null"/>, before the
    /// page is shown. Reports why and returns <see langword="false"/> when it cannot be opened. Never navigates.
    /// </summary>
    protected async Task<bool> LoadAsync(Guid topicId, Guid? itemId, EditorOrigin origin, CancellationToken cancellationToken)
    {
        try
        {
            TItem? existing = null;
            if (itemId is { } id)
            {
                existing = await GetAsync(id, cancellationToken);
                if (existing is null)
                {
                    _feedback.Error($"The {_noun} no longer exists.");
                    return false;
                }
            }

            await InitializeFormAsync(existing, topicId, cancellationToken);

            _target = new Target(topicId, itemId, origin);
            IsExisting = existing is not null;
            PageTitle = IsExisting ? $"Edit {_noun}" : $"New {_noun}";
            SaveText = IsExisting ? "Save" : "Create";
            _originalTitle = existing is null ? string.Empty : TitleOf(existing);

            // Only now: loading the values is not an edit.
            Form.PropertyChanged += OnFormPropertyChanged;
            SaveCommand.NotifyCanExecuteChanged();
            DeleteCommand.NotifyCanExecuteChanged();
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The {_noun} could not be opened: {exception.Message}", exception);
            return false;
        }
    }

    protected abstract Task<TItem?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Fills the form with the stored item, or with the values of a new one in the given topic.</summary>
    protected abstract Task InitializeFormAsync(TItem? existing, Guid topicId, CancellationToken cancellationToken);

    protected abstract string TitleOf(TItem item);

    /// <summary>Stores the form's values as a new item.</summary>
    protected abstract Task CreateAsync();

    /// <summary>Stores the form's values in the item <paramref name="id"/>.</summary>
    protected abstract Task UpdateAsync(Guid id);

    protected abstract Task DeleteAsync(Guid id);

    private void OnFormPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(IEditorForm.Error) or nameof(IEditorForm.HasError):
                break;
            case nameof(IEditorForm.IsValid):
                SaveCommand.NotifyCanExecuteChanged();
                break;
            default:
                _isDirty = true;
                break;
        }
    }

    private async Task OnSaveAsync()
    {
        if (_target is not { } target)
        {
            return;
        }

        Form.Error = null;
        try
        {
            await (target.ItemId is { } id ? UpdateAsync(id) : CreateAsync());
        }
        catch (DomainValidationException exception)
        {
            // The page stays with the values and the reason.
            Form.Error = exception.Message;
            return;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The {_noun} could not be saved: {exception.Message}", exception);
            return;
        }

        _closing = true;
        Close();
    }

    private async Task OnDeleteAsync()
    {
        if (_target is not { ItemId: { } id }
            || !await _feedback.ConfirmAsync($"Delete {_noun}", $"Delete {_noun} \"{_originalTitle}\"? This cannot be undone.", "Delete"))
        {
            return;
        }

        try
        {
            await DeleteAsync(id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The {_noun} could not be deleted: {exception.Message}", exception);
            return;
        }

        _closing = true;
        Close();
    }

    private void Close()
    {
        if (_target is { } target)
        {
            _navigator.ReturnFromEditor(target.Origin, target.TopicId);
        }
    }

    /// <summary>What was opened: a new item of the topic when <paramref name="ItemId"/> is <see langword="null"/>.</summary>
    private sealed record Target(Guid TopicId, Guid? ItemId, EditorOrigin Origin);
}
