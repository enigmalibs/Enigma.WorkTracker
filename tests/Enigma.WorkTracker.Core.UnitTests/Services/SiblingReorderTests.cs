using System;
using System.Collections.Generic;
using Enigma.WorkTracker.Core.Services;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Services;

public sealed class SiblingReorderTests
{
    private static readonly Guid A = new("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid B = new("00000000-0000-0000-0000-00000000000b");
    private static readonly Guid C = new("00000000-0000-0000-0000-00000000000c");
    private static readonly Guid D = new("00000000-0000-0000-0000-00000000000d");
    private static readonly Guid X = new("00000000-0000-0000-0000-0000000000ff");

    private static readonly Guid[] AllShown = [A, B, C, D];
    private static readonly Guid[] WithHidden = [A, X, B, C];
    private static readonly Guid[] ShownOfHidden = [A, B, C];

    public static TheoryData<string, int, int> AllShownCases => new()
    {
        { "A", 2, 1 },
        { "D", 0, -3 },
        { "A", 4, 3 },
        { "C", 4, 1 },
        { "B", 1, 0 },
        { "B", 2, 0 },
    };

    public static TheoryData<string, int, int> HiddenCases => new()
    {
        { "C", 1, -1 },
        { "A", 2, 2 },
        { "A", 3, 3 },
    };

    [Theory]
    [MemberData(nameof(AllShownCases))]
    public void Offset_WhenEverySiblingIsShown(string moved, int slot, int expected)
        => Assert.Equal(expected, SiblingReorder.Offset(AllShown, AllShown, Id(moved), slot));

    [Theory]
    [MemberData(nameof(HiddenCases))]
    public void Offset_WithAHiddenSibling_CountsItInTheFullOrder(string moved, int slot, int expected)
        => Assert.Equal(expected, SiblingReorder.Offset(WithHidden, ShownOfHidden, Id(moved), slot));

    [Fact]
    public void Offset_OfAnUnknownItem_IsZero()
        => Assert.Equal(0, SiblingReorder.Offset(AllShown, AllShown, Guid.NewGuid(), 2));

    [Fact]
    public void Offset_OfAHiddenItem_IsZero()
        => Assert.Equal(0, SiblingReorder.Offset(WithHidden, ShownOfHidden, X, 0));

    [Fact]
    public void Offset_ClampsTheSlot()
    {
        Assert.Equal(-3, SiblingReorder.Offset(AllShown, AllShown, D, -5));
        Assert.Equal(3, SiblingReorder.Offset(AllShown, AllShown, A, 99));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Offset_AppliedAsTheServicesMove_PutsTheItemInTheGap(bool withHidden)
    {
        Guid[] all = withHidden ? WithHidden : AllShown;
        Guid[] shown = withHidden ? ShownOfHidden : AllShown;

        foreach (Guid moved in shown)
        {
            for (int slot = 0; slot <= shown.Length; slot++)
            {
                int offset = SiblingReorder.Offset(all, shown, moved, slot);
                if (offset == 0)
                {
                    continue;
                }

                // As the services do: remove at the item's place, insert at that place plus the offset.
                List<Guid> after = [.. all];
                int fullFrom = after.IndexOf(moved);
                after.RemoveAt(fullFrom);
                after.Insert(fullFrom + offset, moved);

                int at = after.IndexOf(moved);
                if (slot < shown.Length)
                {
                    Assert.Equal(shown[slot], after[at + 1]);
                }
                else
                {
                    Assert.Equal(shown[^1], after[at - 1]);
                }
            }
        }
    }

    private static Guid Id(string name) => name switch
    {
        "A" => A,
        "B" => B,
        "C" => C,
        "D" => D,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };
}
