using System;
using Enigma.WorkTracker.Core.Domain;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Domain;

public sealed class EntityIdTests
{
    private static readonly DateTimeOffset Timestamp = new(2026, 12, 18, 10, 30, 15, 123, TimeSpan.Zero);

    /// <summary>The Unix milliseconds an id starts with: its 12 leading hex digits.</summary>
    internal static long TimestampOf(Guid id) => Convert.ToInt64(id.ToString("N")[..12], 16);

    [Fact]
    public void New_IsAVersion7Uuid()
    {
        Assert.Equal(7, EntityId.New(Timestamp).Version);
    }

    [Fact]
    public void New_StartsWithTheTimestampInUnixMilliseconds()
    {
        Assert.Equal(Timestamp.ToUnixTimeMilliseconds(), TimestampOf(EntityId.New(Timestamp)));
    }

    [Fact]
    public void New_GivesDifferentIdsForTheSameTimestamp()
    {
        Assert.NotEqual(EntityId.New(Timestamp), EntityId.New(Timestamp));
    }

    [Fact]
    public void New_TextSortsByTime()
    {
        string earlier = EntityId.New(Timestamp.AddMilliseconds(-1)).ToString("D");
        string later = EntityId.New(Timestamp).ToString("D");

        Assert.True(string.CompareOrdinal(earlier, later) < 0);
    }
}
