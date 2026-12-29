using Enigma.Icons.Phosphor;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Desktop.Presentation;

/// <summary>The icon of each kind (a presentation concern, kept out of Core).</summary>
public static class KindIcons
{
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
}
