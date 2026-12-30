using System;
using System.Linq;
using Enigma.Icons.Phosphor;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Presentation;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Presentation;

public sealed class KindOptionTests
{
    [Fact]
    public void All_IsEveryKind_InTheEnumsOrder()
        => Assert.Equal(Enum.GetValues<ActivityKind>(), KindOption.All.Select(option => option.Kind));

    [Fact]
    public void EveryKind_HasItsOwnIcon()
    {
        PhosphorIcon[] icons = [.. KindOption.All.Select(option => option.Icon)];

        Assert.Equal(icons.Length, icons.Distinct().Count());
    }
}
