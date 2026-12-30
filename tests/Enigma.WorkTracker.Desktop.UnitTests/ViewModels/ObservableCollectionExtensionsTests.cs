using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using Enigma.WorkTracker.Desktop.ViewModels;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels;

public sealed class ObservableCollectionExtensionsTests
{
    [Theory]
    [InlineData("ABCD", "ABCD", "")]
    [InlineData("ABCD", "BCD", "Remove")]
    [InlineData("ABCD", "ABXCD", "Add")]
    [InlineData("ABCD", "BCDA", "Move")]
    [InlineData("ABCD", "BCAD", "Move")]
    [InlineData("ABCD", "DABC", "Move")]
    [InlineData("ABCD", "", "Remove Remove Remove Remove")]
    public void OneChange_IsOneEvent(string before, string wanted, string events)
    {
        ObservableCollection<char> items = [.. before];
        List<NotifyCollectionChangedAction> raised = Record(items);

        items.BringTo([.. wanted]);

        Assert.Equal(wanted, string.Concat(items));
        Assert.Equal(events, string.Join(' ', raised));
    }

    [Fact]
    public void AnItemWhoseKeyStays_IsKeptAndUpdated()
    {
        Row a = new("a", 1);
        Row b = new("b", 1);
        ObservableCollection<Row> rows = [a, b];

        rows.BringTo(["b:2", "c:3", "a:4"], row => row.Key, text => text[..1], Read, (row, text) => row.Value = Read(text).Value);

        Assert.Same(b, rows[0]);
        Assert.Same(a, rows[2]);
        Assert.Equal([("b", 2), ("c", 3), ("a", 4)], rows.Select(row => (row.Key, row.Value)));

        static Row Read(string text) => new(text[..1], text[2] - '0');
    }

    [Fact]
    public void AnyList_IsBroughtToAnyOther()
    {
        Random random = new(20261230);
        for (int round = 0; round < 2000; round++)
        {
            char[] wanted = [.. Letters(random)];
            ObservableCollection<char> items = [.. Letters(random)];

            items.BringTo(wanted);

            Assert.Equal(wanted, items);
        }
    }

    private static IEnumerable<char> Letters(Random random)
        => Enumerable.Range(0, random.Next(9)).Select(_ => (char)('A' + random.Next(8)));

    private static List<NotifyCollectionChangedAction> Record(INotifyCollectionChanged items)
    {
        List<NotifyCollectionChangedAction> raised = [];
        items.CollectionChanged += (_, e) => raised.Add(e.Action);
        return raised;
    }

    private sealed class Row(string key, int value)
    {
        public string Key { get; } = key;

        public int Value { get; set; } = value;
    }
}
