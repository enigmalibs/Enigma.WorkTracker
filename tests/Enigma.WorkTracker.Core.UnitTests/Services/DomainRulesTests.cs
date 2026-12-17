using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Services;

public sealed class DomainRulesTests
{
    [Fact]
    public void NormalizeTags_TrimsAndLowerCases_AndKeepsTheOrder()
    {
        List<string> errors = [];

        IReadOnlyList<string> tags = DomainRules.NormalizeTags(["  ERP ", "Client-A", "urgent"], errors);

        Assert.Empty(errors);
        Assert.Equal(["erp", "client-a", "urgent"], tags);
    }

    [Fact]
    public void NormalizeTags_DropsEmptyEntriesAndDuplicates_KeepingTheFirst()
    {
        List<string> errors = [];

        IReadOnlyList<string> tags = DomainRules.NormalizeTags(["b", "", "   ", "A", "B", "a"], errors);

        Assert.Empty(errors);
        Assert.Equal(["b", "a"], tags);
    }

    [Fact]
    public void NormalizeTags_Null_IsNoTag()
    {
        List<string> errors = [];

        IReadOnlyList<string> tags = DomainRules.NormalizeTags(null, errors);

        Assert.Empty(errors);
        Assert.Empty(tags);
    }

    [Fact]
    public void NormalizeTags_ATagWithAComma_IsAnError()
    {
        List<string> errors = [];

        IReadOnlyList<string> tags = DomainRules.NormalizeTags(["ok", "a,b"], errors);

        string error = Assert.Single(errors);
        Assert.Contains("comma", error, StringComparison.Ordinal);
        Assert.Equal(["ok"], tags);
    }

    [Fact]
    public void NormalizeTags_ATagLongerThan40Characters_IsAnError()
    {
        List<string> errors = [];

        DomainRules.NormalizeTags([new string('x', 40)], errors);
        Assert.Empty(errors);

        DomainRules.NormalizeTags([new string('x', 41)], errors);
        string error = Assert.Single(errors);
        Assert.Contains("at most 40 characters", error, StringComparison.Ordinal);
    }

    [Fact]
    public void NormalizeTags_MoreThan20Tags_IsAnError()
    {
        List<string> errors = [];

        DomainRules.NormalizeTags(Enumerable.Range(1, 20).Select(i => "t" + i), errors);
        Assert.Empty(errors);

        DomainRules.NormalizeTags(Enumerable.Range(1, 21).Select(i => "t" + i), errors);
        string error = Assert.Single(errors);
        Assert.Contains("at most 20 tags", error, StringComparison.Ordinal);
    }

    [Fact]
    public void NormalizeTags_DuplicatesDoNotCountTowardTheLimit()
    {
        List<string> errors = [];

        DomainRules.NormalizeTags([.. Enumerable.Range(1, 20).Select(i => "t" + i), "T1", " t2 "], errors);

        Assert.Empty(errors);
    }

    [Fact]
    public void NormalizeOccurredAt_Exact_TruncatesToTheMinute()
    {
        DateTime value = new(2026, 12, 12, 14, 37, 21, 500, DateTimeKind.Local);

        DateTime normalized = DomainRules.NormalizeOccurredAt(value, FollowUpDatePrecision.Exact);

        Assert.Equal(new DateTime(2026, 12, 12, 14, 37, 0), normalized);
        Assert.Equal(DateTimeKind.Unspecified, normalized.Kind);
    }

    [Theory]
    [InlineData(FollowUpDatePrecision.Day)]
    [InlineData(FollowUpDatePrecision.Approximate)]
    public void NormalizeOccurredAt_DayOrApproximate_KeepsTheDateOnly(FollowUpDatePrecision precision)
    {
        DateTime value = new(2026, 12, 12, 14, 37, 21, DateTimeKind.Utc);

        DateTime normalized = DomainRules.NormalizeOccurredAt(value, precision);

        Assert.Equal(new DateTime(2026, 12, 12, 0, 0, 0), normalized);
        Assert.Equal(DateTimeKind.Unspecified, normalized.Kind);
    }
}
