using System;
using System.Collections.Frozen;
using System.Threading;
using Avalonia.Media;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>The icon of each kind (a presentation concern, kept out of Core).</summary>
public static class KindIcons
{
    // Made at the first use of a geometry, not of an icon name: parsing one needs the rendering platform. A failure
    // is not kept, and nothing changes the table once it is made.
    private static readonly Lazy<FrozenDictionary<ActivityKind, Geometry>> Geometries = new(CreateGeometries, LazyThreadSafetyMode.PublicationOnly);

    public static PhosphorIcon IconOf(ActivityKind kind) => kind switch
    {
        ActivityKind.General => PhosphorIcon.Note,
        ActivityKind.Meeting => PhosphorIcon.UsersThree,
        ActivityKind.PhoneCall => PhosphorIcon.Phone,
        ActivityKind.Email => PhosphorIcon.EnvelopeSimple,
        ActivityKind.Message => PhosphorIcon.ChatText,
        ActivityKind.ClientVisit => PhosphorIcon.MapPin,
        ActivityKind.Development => PhosphorIcon.Code,
        ActivityKind.Bug => PhosphorIcon.Bug,
        ActivityKind.Repair => PhosphorIcon.Wrench,
        ActivityKind.Test => PhosphorIcon.Flask,
        ActivityKind.Review => PhosphorIcon.Eye,
        ActivityKind.Documentation => PhosphorIcon.FileText,
        ActivityKind.Research => PhosphorIcon.MagnifyingGlass,
        ActivityKind.Decision => PhosphorIcon.Gavel,
        ActivityKind.Deployment => PhosphorIcon.RocketLaunch,
        ActivityKind.Administrative => PhosphorIcon.Receipt,
        ActivityKind.Training => PhosphorIcon.GraduationCap,
        ActivityKind.Support => PhosphorIcon.Headset,
        ActivityKind.Planning => PhosphorIcon.CalendarCheck,
        _ => PhosphorIcon.Note,
    };

    /// <summary>The icon as a geometry, for an <c>IconData</c> slot; the same instance for every row of a kind.</summary>
    public static Geometry GeometryOf(ActivityKind kind)
        => Geometries.Value.TryGetValue(kind, out Geometry? geometry) ? geometry : Geometries.Value[ActivityKind.General];

    private static FrozenDictionary<ActivityKind, Geometry> CreateGeometries()
        => Enum.GetValues<ActivityKind>().ToFrozenDictionary(kind => kind, kind => PhosphorIconSet.Instance.GetGlyph(IconOf(kind), PhosphorWeight.Regular).ToGeometry());
}
