using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Data;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.FollowUps;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>The timeline of a topic: its follow-ups, newest first, searched here.</summary>
public sealed class TopicTimelineViewModel : ObservableObject
{
    private readonly IFollowUpService _followUps;
    private readonly IPageNavigator _navigator;
    private readonly IUserFeedback _feedback;
    private readonly FollowUpCardActions _actions;
    private string _searchTerm = string.Empty;
    private int _loadVersion;

    public TopicTimelineViewModel(IFollowUpService followUps, IPageNavigator navigator, IUserFeedback feedback)
    {
        _followUps = followUps;
        _navigator = navigator;
        _feedback = feedback;
        _actions = new FollowUpCardActions(OnEditAsync, OnDeleteAsync);

        // Before Source: the wrapper reads the Filter event once, while Source is being assigned.
        CardsView.Filter += OnFilter;
        CardsView.Source = Cards;
        if (CardsView.View is { } view)
        {
            view.CollectionChanged += OnViewChanged;
        }

        NewFollowUpCommand = new AsyncRelayCommand(OnNewFollowUpAsync, () => TopicId is not null);
        ExpandAllCommand = new RelayCommand(() => SetAllExpanded(true), () => Cards.Count > 0);
        CollapseAllCommand = new RelayCommand(() => SetAllExpanded(false), () => Cards.Count > 0);
    }

    /// <summary>In the service's order: newest first.</summary>
    public ObservableCollection<FollowUpCardViewModel> Cards { get; } = [];

    public CollectionViewSource CardsView { get; } = new();

    /// <summary>The topic shown; <see langword="null"/> before the first load.</summary>
    public Guid? TopicId { get; private set; }

    /// <summary>Matched, ignoring case, against the title and the description.</summary>
    public string SearchText
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                _searchTerm = (value ?? string.Empty).Trim().ToLowerInvariant();
                CardsView.View?.Refresh();
            }
        }
    } = string.Empty;

    /// <summary>"7 follow-ups": the follow-ups listed.</summary>
    public string CountText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Nothing is listed.</summary>
    public bool IsEmpty
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsNoMatch));
            }
        }
    }

    /// <summary>The topic has no follow-up: "No follow-up in this topic".</summary>
    public bool HasNoFollowUp
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsNoMatch));
            }
        }
    }

    /// <summary>Follow-ups exist but the search hides them all.</summary>
    public bool ShowsNoMatch => IsEmpty && !HasNoFollowUp;

    public AsyncRelayCommand NewFollowUpCommand { get; }

    /// <summary>Expands every card of the topic.</summary>
    public RelayCommand ExpandAllCommand { get; }

    /// <summary>Collapses every card of the topic.</summary>
    public RelayCommand CollapseAllCommand { get; }

    /// <summary>
    /// Lists the follow-ups of <paramref name="topicId"/>; a newer load started meanwhile wins. Reloading the
    /// same topic keeps the expanded cards expanded.
    /// </summary>
    public async Task LoadAsync(Guid topicId, CancellationToken cancellationToken = default)
    {
        int version = ++_loadVersion;
        HashSet<Guid> expanded = TopicId == topicId ? [.. Cards.Where(card => card.IsExpanded).Select(card => card.Id)] : [];
        if (TopicId != topicId)
        {
            TopicId = topicId;
            NewFollowUpCommand.NotifyCanExecuteChanged();
        }

        IReadOnlyList<FollowUp> followUps;
        try
        {
            followUps = await _followUps.GetAllAsync(new FollowUpQuery { TopicId = topicId }, cancellationToken);
        }
        catch (StorageException exception)
        {
            _feedback.Error("The follow-ups could not be loaded", exception);
            return;
        }

        if (version != _loadVersion)
        {
            return;
        }

        using (CardsView.View?.DeferRefresh())
        {
            Cards.Clear();
            foreach (FollowUp followUp in followUps)
            {
                FollowUpCardViewModel card = new(followUp, _actions);
                card.IsExpanded = expanded.Contains(card.Id);
                Cards.Add(card);
            }
        }

        HasNoFollowUp = Cards.Count == 0;
        UpdateCounts();
        ExpandAllCommand.NotifyCanExecuteChanged();
        CollapseAllCommand.NotifyCanExecuteChanged();
    }

    private void SetAllExpanded(bool expanded)
    {
        foreach (FollowUpCardViewModel card in Cards)
        {
            card.IsExpanded = expanded;
        }
    }

    private async Task OnNewFollowUpAsync()
    {
        if (TopicId is { } topicId)
        {
            // The topic page reloads when the editor returns to it.
            await _navigator.OpenFollowUpEditorAsync(new FollowUpEditorRequest(topicId, null));
        }
    }

    private Task OnEditAsync(Guid followUpId)
        => TopicId is { } topicId
            ? _navigator.OpenFollowUpEditorAsync(new FollowUpEditorRequest(topicId, followUpId))
            : Task.CompletedTask;

    private async Task OnDeleteAsync(FollowUpCardViewModel card)
    {
        if (!await _feedback.ConfirmAsync("Delete follow-up", $"Delete follow-up \"{card.Title}\"? This cannot be undone.", "Delete"))
        {
            return;
        }

        try
        {
            await _followUps.DeleteAsync(card.Id);
        }
        catch (Exception exception) when (exception is KeyNotFoundException or StorageException)
        {
            _feedback.Error("The follow-up could not be deleted", exception);
        }
    }

    private void OnViewChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateCounts();

    private void UpdateCounts()
    {
        int count = CardsView.View?.Count ?? 0;
        CountText = Quantity.Of(count, "follow-up");
        IsEmpty = count == 0;
    }

    private void OnFilter(object? sender, FilterEventArgs e)
        => e.Accepted = e.Item is FollowUpCardViewModel card
            && (_searchTerm.Length == 0 || card.SearchText.Contains(_searchTerm, StringComparison.Ordinal));
}
