using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>
/// How the topic page shares its room between the tasks and the timeline: side by side or stacked.
/// The choice is applied at once and remembered in the settings.
/// </summary>
public sealed class TopicLayoutViewModel : ObservableObject
{
    private readonly IAppSettingsStore _settings;
    private readonly IUserFeedback _feedback;

    public TopicLayoutViewModel(IAppSettingsStore settings, IUserFeedback feedback)
    {
        _settings = settings;
        _feedback = feedback;
        Orientation = settings.Current.TopicSplit;
    }

    public TopicSplitOrientation Orientation
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsSideBySide));
                OnPropertyChanged(nameof(IsStacked));
                if (value != _settings.Current.TopicSplit)
                {
                    _ = SaveAsync(value);
                }
            }
        }
    }

    /// <summary>The tasks on the left, the timeline on the right. Unchecking it does nothing: the other button does.</summary>
    public bool IsSideBySide
    {
        get => Orientation == TopicSplitOrientation.SideBySide;
        set => Choose(value, TopicSplitOrientation.SideBySide);
    }

    /// <summary>The tasks above the timeline. Unchecking it does nothing: the other button does.</summary>
    public bool IsStacked
    {
        get => Orientation == TopicSplitOrientation.Stacked;
        set => Choose(value, TopicSplitOrientation.Stacked);
    }

    // A checked toggle clicked again stays checked: one of the two layouts is always chosen.
    private void Choose(bool chosen, TopicSplitOrientation orientation)
    {
        if (chosen)
        {
            Orientation = orientation;
        }
        else
        {
            OnPropertyChanged(orientation == TopicSplitOrientation.SideBySide ? nameof(IsSideBySide) : nameof(IsStacked));
        }
    }

    // The layout has already switched; a failed save only means it is not remembered.
    private async Task SaveAsync(TopicSplitOrientation orientation)
    {
        try
        {
            await _settings.SaveAsync(_settings.Current with { TopicSplit = orientation });
        }
        catch (Exception exception)
        {
            _feedback.Error($"The layout could not be saved: {exception.Message}", exception);
        }
    }
}
