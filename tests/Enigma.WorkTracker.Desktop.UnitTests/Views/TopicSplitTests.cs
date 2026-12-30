using Avalonia.Controls;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

public sealed class TopicSplitTests
{
    private static readonly GridLength Star = new(1, GridUnitType.Star);

    [Fact]
    public void Default_ShortTasks_GetWhatTheyNeed()
        => Assert.Equal((new GridLength(200), Star), TopicSplit.Default(tasks: 200, timeline: 900, available: 1000));

    [Fact]
    public void Default_ShortTimeline_GetsWhatItNeeds()
        => Assert.Equal((Star, new GridLength(200)), TopicSplit.Default(tasks: 900, timeline: 200, available: 1000));

    [Fact]
    public void Default_NeverBelowTheLeastHeight()
    {
        Assert.Equal((new GridLength(TopicSplit.MinSection), Star), TopicSplit.Default(tasks: 10, timeline: 900, available: 1000));
        Assert.Equal((Star, new GridLength(TopicSplit.MinSection)), TopicSplit.Default(tasks: 900, timeline: 10, available: 1000));
    }

    [Fact]
    public void Default_TwoLongLists_ShareTheHeight()
        => Assert.Equal((Star, Star), TopicSplit.Default(tasks: 500, timeline: 500, available: 1000));

    [Fact]
    public void Default_TwoShortLists_TheTimelineTakesTheRest()
        => Assert.Equal((new GridLength(200), Star), TopicSplit.Default(tasks: 200, timeline: 200, available: 1000));

    [Fact]
    public void FromRatio_IsTheTasksShare()
    {
        (GridLength tasks, GridLength timeline) = TopicSplit.FromRatio(0.25);

        Assert.Equal(new GridLength(0.25, GridUnitType.Star), tasks);
        Assert.Equal(new GridLength(0.75, GridUnitType.Star), timeline);
    }
}
