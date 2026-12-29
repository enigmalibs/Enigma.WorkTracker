using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Presentation;

namespace Enigma.WorkTracker.Desktop.ViewModels.FollowUps;

/// <summary>
/// The form of the follow-up editor page. The date is entered as a day, an optional time and an "approximate"
/// flag; <see cref="FollowUpDate.Compose"/> turns them into the stored date and precision.
/// </summary>
public sealed class FollowUpEditorViewModel : ObservableValidator, IEditorForm
{
    private readonly IWorkspaceService _workspace;
    private readonly TimeProvider _time;

    public FollowUpEditorViewModel(IWorkspaceService workspace, TimeProvider time)
    {
        _workspace = workspace;
        _time = time;
        NoTimeCommand = new RelayCommand(() => Time = null);
    }

    [Required(ErrorMessage = "The title is required.")]
    [MaxLength(DomainLimits.TitleMaxLength, ErrorMessage = "The title must be at most {1:N0} characters.")]
    public string Title
    {
        get;
        set
        {
            if (SetProperty(ref field, value, true))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    } = string.Empty;

    /// <summary>Every kind, in the enum's order.</summary>
    public IReadOnlyList<KindOption> Kinds => KindOption.All;

    public KindOption? SelectedKind
    {
        get;
        set
        {
            // A list box may clear its selection; the form always has a kind.
            if (value is not null)
            {
                SetProperty(ref field, value);
            }
        }
    } = KindOption.All[0];

    /// <summary>The day, for <c>CalendarDatePicker.SelectedDate</c>; required.</summary>
    public DateTime? Date
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>The time of day, for <c>TimePicker.SelectedTime</c>; <see langword="null"/> when it is not known.</summary>
    public TimeSpan? Time { get; set => SetProperty(ref field, value); }

    public RelayCommand NoTimeCommand { get; }

    /// <summary>The day is an estimate: the time is ignored.</summary>
    public bool IsApproximate
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsTimeEnabled));
            }
        }
    }

    public bool IsTimeEnabled => !IsApproximate;

    /// <summary>"Project › Topic" for every active topic, plus the follow-up's own topic when it is archived.</summary>
    public IReadOnlyList<EditorOption<Guid>> Topics { get; private set => SetProperty(ref field, value); } = [];

    /// <summary>Another topic moves the follow-up.</summary>
    public EditorOption<Guid>? SelectedTopic
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>Markdown.</summary>
    [MaxLength(DomainLimits.FollowUpDescriptionMaxLength, ErrorMessage = "The description must be at most {1:N0} characters.")]
    public string Description
    {
        get;
        set
        {
            if (SetProperty(ref field, value, true))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    } = string.Empty;

    /// <summary>Why the service refused the last save; shown above the fields.</summary>
    public string? Error
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => Error is not null;

    /// <summary>No validation error, a non-blank title, a date and a topic.</summary>
    public bool IsValid => !HasErrors && !string.IsNullOrWhiteSpace(Title) && Date is not null && SelectedTopic is not null;

    /// <summary>
    /// Loads the topic list, then copies <paramref name="existing"/>, else starts a follow-up in
    /// <paramref name="topicId"/> dated now.
    /// </summary>
    public async Task InitializeAsync(FollowUp? existing, Guid topicId, CancellationToken cancellationToken = default)
    {
        Guid currentTopic = existing?.TopicId ?? topicId;
        Topics = TopicOptions.Build(await _workspace.GetOverviewAsync(includeArchived: true, cancellationToken), currentTopic);
        SelectedTopic = Topics.FirstOrDefault(option => option.Value == currentTopic);

        if (existing is null)
        {
            DateTime now = _time.GetLocalNow().DateTime;
            Date = now.Date;
            Time = new TimeSpan(now.Hour, now.Minute, 0);
            return;
        }

        Title = existing.Title;
        SelectedKind = Kinds.First(option => option.Kind == existing.Kind);
        Date = existing.OccurredAt.Date;
        Time = existing.Precision == FollowUpDatePrecision.Exact ? existing.OccurredAt.TimeOfDay : null;
        IsApproximate = existing.Precision == FollowUpDatePrecision.Approximate;
        Description = existing.Description ?? string.Empty;
    }

    /// <summary>The form's values; only a valid form is saved, so <see cref="Date"/> is set.</summary>
    public FollowUpDraft ToDraft()
    {
        DateOnly date = DateOnly.FromDateTime(Date ?? _time.GetLocalNow().DateTime);
        (DateTime occurredAt, FollowUpDatePrecision precision) = FollowUpDate.Compose(
            date,
            Time is { } time ? TimeOnly.FromTimeSpan(time) : null,
            IsApproximate);
        return new FollowUpDraft
        {
            TopicId = SelectedTopic?.Value ?? Guid.Empty,
            OccurredAt = occurredAt,
            Precision = precision,
            Kind = SelectedKind?.Kind ?? ActivityKind.General,
            Title = Title,
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description,
        };
    }
}
