using System;
using System.Globalization;
using Enigma.WorkTracker.Core.Domain;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Domain;

public sealed class FollowUpDateTests
{
    private static readonly DateOnly Date = new(2026, 12, 12);

    [Fact]
    public void Compose_Approximate_IsMidnight_WhateverTheTime()
    {
        (DateTime occurredAt, FollowUpDatePrecision precision) = FollowUpDate.Compose(Date, new TimeOnly(14, 37), approximate: true);

        Assert.Equal(new DateTime(2026, 12, 12, 0, 0, 0), occurredAt);
        Assert.Equal(FollowUpDatePrecision.Approximate, precision);
    }

    [Fact]
    public void Compose_Approximate_WithoutTime_IsMidnight()
    {
        Assert.Equal(
            (new DateTime(2026, 12, 12), FollowUpDatePrecision.Approximate),
            FollowUpDate.Compose(Date, null, approximate: true));
    }

    [Fact]
    public void Compose_WithTime_IsExact_AtThatTime()
    {
        (DateTime occurredAt, FollowUpDatePrecision precision) = FollowUpDate.Compose(Date, new TimeOnly(14, 37), approximate: false);

        Assert.Equal(new DateTime(2026, 12, 12, 14, 37, 0), occurredAt);
        Assert.Equal(DateTimeKind.Unspecified, occurredAt.Kind);
        Assert.Equal(FollowUpDatePrecision.Exact, precision);
    }

    [Fact]
    public void Compose_WithoutTime_IsDay_AtMidnight()
    {
        Assert.Equal(
            (new DateTime(2026, 12, 12), FollowUpDatePrecision.Day),
            FollowUpDate.Compose(Date, null, approximate: false));
    }

    [Theory]
    [InlineData(FollowUpDatePrecision.Exact, "12/12/2026 14:37")]
    [InlineData(FollowUpDatePrecision.Day, "12/12/2026")]
    [InlineData(FollowUpDatePrecision.Approximate, "≈ 12/12/2026")]
    public void Format_FollowsThePrecision(FollowUpDatePrecision precision, string expected)
    {
        Assert.Equal(expected, FollowUpDate.Format(new DateTime(2026, 12, 12, 14, 37, 0), precision, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Format_UsesTheGivenCulture()
    {
        CultureInfo culture = CultureInfo.GetCultureInfo("de-CH");
        DateTime value = new(2026, 12, 12, 14, 37, 0);

        Assert.Equal(value.ToString("g", culture), FollowUpDate.Format(value, FollowUpDatePrecision.Exact, culture));
        Assert.Equal("≈ " + value.ToString("d", culture), FollowUpDate.Format(value, FollowUpDatePrecision.Approximate, culture));
        Assert.NotEqual(
            FollowUpDate.Format(value, FollowUpDatePrecision.Day, CultureInfo.InvariantCulture),
            FollowUpDate.Format(value, FollowUpDatePrecision.Day, culture));
    }

    [Fact]
    public void Format_UnknownPrecision_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FollowUpDate.Format(DateTime.Now, (FollowUpDatePrecision)42, CultureInfo.InvariantCulture));
    }
}
