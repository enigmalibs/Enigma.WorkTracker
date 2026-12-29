using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Desktop.Presentation;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Presentation;

public sealed class ExchangeTextTests
{
    [Theory]
    [InlineData(0, 0, 0, 0, "nothing")]
    [InlineData(0, 0, 3, 0, "3 tasks")]
    [InlineData(1, 0, 0, 1, "1 project and 1 follow-up")]
    [InlineData(1, 2, 9, 1, "1 project, 2 topics, 9 tasks and 1 follow-up")]
    public void Describe_LeavesTheZerosOut(int projects, int topics, int tasks, int followUps, string expected)
        => Assert.Equal(expected, ExchangeText.Describe(new ExchangeCounts(projects, topics, tasks, followUps)));

    [Theory]
    [InlineData(0, "0 topics")]
    [InlineData(1, "1 topic")]
    [InlineData(2, "2 topics")]
    public void Count_IsSingularForOneOnly(int count, string expected) => Assert.Equal(expected, ExchangeText.Count(count, "topic"));
}
