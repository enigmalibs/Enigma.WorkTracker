using System;
using System.Globalization;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Presentation;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Presentation;

public sealed class DisplayTextTests
{
    private static readonly DateOnly Today = new(2026, 12, 29);

    [Fact]
    public void EveryValue_HasItsOwnLabel()
    {
        AssertDistinct([.. Enum.GetValues<TaskItemStatus>().Select(DisplayText.Label)]);
        AssertDistinct([.. Enum.GetValues<TaskPriority>().Select(DisplayText.Label)]);
        AssertDistinct([.. Enum.GetValues<ActivityKind>().Select(DisplayText.Label)]);
    }

    /// <summary>A label falls back to the enum's name, which shows as two words run together.</summary>
    [Fact]
    public void NoLabel_IsARawEnumName()
    {
        string[] labels =
        [
            .. Enum.GetValues<TaskItemStatus>().Select(DisplayText.Label),
            .. Enum.GetValues<TaskPriority>().Select(DisplayText.Label),
            .. Enum.GetValues<ActivityKind>().Select(DisplayText.Label),
        ];

        Assert.All(labels, label => Assert.DoesNotContain(label.Skip(1), char.IsUpper));
    }

    [Fact]
    public void DueLabel_NamesTheNearDays()
    {
        Assert.Equal(string.Empty, DisplayText.DueLabel(null, Today));
        Assert.Equal("Today", DisplayText.DueLabel(Today, Today));
        Assert.Equal("Tomorrow", DisplayText.DueLabel(Today.AddDays(1), Today));
        Assert.Equal(Today.AddDays(2).ToString("d", CultureInfo.CurrentCulture), DisplayText.DueLabel(Today.AddDays(2), Today));
        Assert.Equal(Today.AddDays(-1).ToString("d", CultureInfo.CurrentCulture), DisplayText.DueLabel(Today.AddDays(-1), Today));
    }

    private static void AssertDistinct(string[] labels)
    {
        Assert.DoesNotContain(string.Empty, labels);
        Assert.Equal(labels.Length, labels.Distinct().Count());
    }
}
