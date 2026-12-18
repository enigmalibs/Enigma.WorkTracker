using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Icons.Phosphor;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>One choice of the kind picker.</summary>
public sealed record KindOption(ActivityKind Kind, string Label, PhosphorIcon Icon)
{
    /// <summary>Every kind, in the enum's order.</summary>
    public static IReadOnlyList<KindOption> All { get; } =
        [.. Enum.GetValues<ActivityKind>().Select(kind => new KindOption(kind, DisplayText.Label(kind), KindIcons.IconOf(kind)))];
}
