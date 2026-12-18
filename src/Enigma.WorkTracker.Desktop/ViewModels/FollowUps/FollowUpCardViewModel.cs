using System;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Presentation;

namespace Enigma.WorkTracker.Desktop.ViewModels.FollowUps;

/// <summary>What a follow-up card asks its timeline to do.</summary>
public sealed record FollowUpCardActions(Func<Guid, Task> Edit, Func<FollowUpCardViewModel, Task> Delete);

/// <summary>
/// One follow-up of a topic's timeline. Its markdown is handed to the view only while the card is expanded:
/// a topic may hold hundreds of long summaries.
/// </summary>
public sealed class FollowUpCardViewModel : ObservableObject
{
    private const int PreviewLength = 240;

    private readonly string? _description;

    public FollowUpCardViewModel(FollowUp followUp, FollowUpCardActions actions)
    {
        ArgumentNullException.ThrowIfNull(followUp);
        ArgumentNullException.ThrowIfNull(actions);
        Id = followUp.Id;
        Title = followUp.Title;
        KindGeometry = KindIcons.GeometryOf(followUp.Kind);
        KindLabel = DisplayText.Label(followUp.Kind);
        DateText = FollowUpDate.Format(followUp.OccurredAt, followUp.Precision, CultureInfo.CurrentCulture);
        _description = followUp.Description;
        HasDescription = !string.IsNullOrWhiteSpace(followUp.Description);
        string flat = (followUp.Description ?? string.Empty).ReplaceLineEndings(" ");
        Preview = flat.Length <= PreviewLength ? flat : flat[..PreviewLength] + "…";
        SearchText = string.Join('\n', followUp.Title, KindLabel, followUp.Description ?? string.Empty).ToLowerInvariant();

        EditCommand = new AsyncRelayCommand(() => actions.Edit(Id));
        DeleteCommand = new AsyncRelayCommand(() => actions.Delete(this));
    }

    public Guid Id { get; }

    public string Title { get; }

    /// <summary>The kind's icon, for the card's <c>IconData</c>.</summary>
    public Geometry KindGeometry { get; }

    public string KindLabel { get; }

    /// <summary>"Kind, date: Title", for screen readers: the icon alone says nothing.</summary>
    public string AutomationName => $"{KindLabel}, {DateText}: {Title}";

    /// <summary>The card's header: the date first, so it reads at a glance in a collapsed timeline.</summary>
    public string HeaderText => $"{DateText} · {Title}";

    /// <summary>The date as <see cref="FollowUpDate.Format"/> words it in the current culture.</summary>
    public string DateText { get; }

    /// <summary>The first 240 characters of the description, on one line, ending with "…" when cut.</summary>
    public string Preview { get; }

    public bool HasDescription { get; }

    /// <summary>Title, kind and description, lower-cased.</summary>
    public string SearchText { get; }

    public bool IsExpanded
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(RenderedDescription));
                OnPropertyChanged(nameof(PreviewText));
            }
        }
    }

    /// <summary>The description while expanded; <see langword="null"/> otherwise, so nothing is rendered.</summary>
    public string? RenderedDescription => IsExpanded ? _description : null;

    /// <summary>
    /// The preview of the description while the card is collapsed; <see langword="null"/> when expanded or
    /// when there is no description, so the card shows no second line.
    /// </summary>
    public string? PreviewText => IsExpanded || !HasDescription ? null : Preview;

    public AsyncRelayCommand EditCommand { get; }

    public AsyncRelayCommand DeleteCommand { get; }
}
