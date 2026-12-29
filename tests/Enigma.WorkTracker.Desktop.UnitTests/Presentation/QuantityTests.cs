using Enigma.WorkTracker.Desktop.Presentation;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Presentation;

public sealed class QuantityTests
{
    [Theory]
    [InlineData(0, "topic", "0 topics")]
    [InlineData(1, "topic", "1 topic")]
    [InlineData(2, "topic", "2 topics")]
    [InlineData(1, "open task", "1 open task")]
    [InlineData(12, "open task", "12 open tasks")]
    public void Of_IsSingularForOneOnly(int count, string noun, string expected) => Assert.Equal(expected, Quantity.Of(count, noun));

    [Theory]
    [InlineData(0, 0, 0, "")]
    [InlineData(0, 1, 0, "1 task")]
    [InlineData(2, 0, 1, "2 topics and 1 follow-up")]
    [InlineData(3, 12, 5, "3 topics, 12 tasks and 5 follow-ups")]
    public void List_LeavesTheZerosOut(int topics, int tasks, int followUps, string expected)
        => Assert.Equal(expected, Quantity.List([(topics, "topic"), (tasks, "task"), (followUps, "follow-up")]));
}
