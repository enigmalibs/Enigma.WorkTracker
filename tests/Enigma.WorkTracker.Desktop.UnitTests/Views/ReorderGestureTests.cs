using System.Collections.Generic;
using Avalonia;
using Enigma.WorkTracker.Desktop.Views;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Views;

public sealed class ReorderGestureTests
{
    // Three rows of 100 from 50: 50-150, 150-250, 250-350.
    private static readonly IReadOnlyList<(double Top, double Height)> Rows = ReorderGesture.Stack(50, [100, 100, 100]);

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(3.9, 0, false)]
    [InlineData(4, 0, true)]
    [InlineData(-3, -3, true)]
    public void IsDrag_FromTheThreshold_InAnyDirection(double x, double y, bool expected)
        => Assert.Equal(expected, ReorderGesture.IsDrag(new Point(10, 10), new Point(10 + x, 10 + y)));

    [Fact]
    public void Stack_LaysRowsOutOneAfterTheOther()
        => Assert.Equal([(50, 100), (150, 100), (250, 100)], Rows);

    [Theory]
    [InlineData(-20, 0)]
    [InlineData(99.9, 0)]
    [InlineData(100, 1)]
    [InlineData(199.9, 1)]
    [InlineData(200, 2)]
    [InlineData(300, 3)]
    [InlineData(1000, 3)]
    public void SlotFor_IsTheGapBeforeTheFirstRowWhoseMiddleIsBelow(double y, int expected)
        => Assert.Equal(expected, ReorderGesture.SlotFor(y, Rows));

    [Fact]
    public void SlotFor_AnEmptyList_IsItsOnlySlot() => Assert.Equal(0, ReorderGesture.SlotFor(10, []));

    [Theory]
    [InlineData(1, 0, true)]
    [InlineData(1, 1, false)]
    [InlineData(1, 2, false)]
    [InlineData(1, 3, true)]
    public void Moves_NotIntoTheGapsAroundTheRow(int from, int slot, bool expected)
        => Assert.Equal(expected, ReorderGesture.Moves(from, slot));

    [Theory]
    [InlineData(100, 20, 80)]
    [InlineData(5, 20, 0)]
    [InlineData(395, 20, 350)]
    public void GhostTop_FollowsThePointer_InsideTheLayer(double pointer, double grab, double expected)
        => Assert.Equal(expected, ReorderGesture.GhostTop(pointer, grab, height: 50, layer: 400));

    [Fact]
    public void GhostTop_OfACopyTallerThanTheLayer_IsTheTop()
        => Assert.Equal(0, ReorderGesture.GhostTop(100, 0, height: 500, layer: 400));

    [Theory]
    [InlineData(0, -24)]
    [InlineData(-50, -24)]
    [InlineData(16, -12)]
    [InlineData(31.9, -6)]
    [InlineData(32, 0)]
    [InlineData(150, 0)]
    [InlineData(268, 0)]
    [InlineData(284, 12)]
    [InlineData(300, 24)]
    public void ScrollFor_GrowsTowardsTheEdge(double y, double expected)
        => Assert.Equal(expected, ReorderGesture.ScrollFor(y, viewportHeight: 300), precision: 6);

    [Fact]
    public void ScrollFor_AShortList_KeepsAMiddleThatDoesNotScroll()
        => Assert.Equal(0, ReorderGesture.ScrollFor(15, viewportHeight: 30));

    [Fact]
    public void ScrollFor_NoViewport_DoesNotScroll() => Assert.Equal(0, ReorderGesture.ScrollFor(0, viewportHeight: 0));
}
