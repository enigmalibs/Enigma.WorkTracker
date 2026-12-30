using System;
using Avalonia.Controls;

namespace Enigma.WorkTracker.Desktop.Views.Pages;

/// <summary>How the tasks and the timeline share the room when a topic opens.</summary>
internal static class TopicSplit
{
    /// <summary>The least height a stacked section is given.</summary>
    public const double MinSection = 120;

    /// <summary>The least width a section is given side by side: room for its toolbar's search box.</summary>
    public const double MinColumn = 280;

    /// <summary>The room an empty list's message needs.</summary>
    public const double EmptyList = 96;

    /// <summary>The share side-by-side sections start with: the two lists are as tall as the page in both columns.</summary>
    public const double SideBySideRatio = 0.5;

    /// <summary>
    /// Stacked: a section that needs less than half gets what it needs and the other takes the rest; two
    /// sections that both need more share the height equally.
    /// </summary>
    public static (GridLength Tasks, GridLength Timeline) Default(double tasks, double timeline, double available)
    {
        GridLength star = new(1, GridUnitType.Star);
        double half = available / 2;
        if (tasks < half && tasks <= timeline)
        {
            return (new GridLength(Math.Max(tasks, MinSection)), star);
        }

        return timeline < half ? (star, new GridLength(Math.Max(timeline, MinSection))) : (star, star);
    }

    /// <summary>A split given as the tasks' share of the room.</summary>
    public static (GridLength Tasks, GridLength Timeline) FromRatio(double ratio)
        => (new GridLength(ratio, GridUnitType.Star), new GridLength(1 - ratio, GridUnitType.Star));
}
