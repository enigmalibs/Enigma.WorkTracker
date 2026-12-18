using System.Collections.Generic;
using Avalonia.Media;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>The icon of each kind (a presentation concern, kept out of Core).</summary>
public static class KindIcons
{
    private static readonly Dictionary<ActivityKind, Geometry> Geometries = [];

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

    /// <summary>The icon as a geometry, for an <c>IconData</c> slot; made once per kind. UI thread only.</summary>
    public static Geometry GeometryOf(ActivityKind kind)
    {
        if (!Geometries.TryGetValue(kind, out Geometry? geometry))
        {
            geometry = PhosphorIconSet.Instance.GetGlyph(IconOf(kind), PhosphorWeight.Regular).ToGeometry();
            Geometries[kind] = geometry;
        }

        return geometry;
    }
}
