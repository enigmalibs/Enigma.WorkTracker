namespace Enigma.WorkTracker.Core.Domain;

/// <summary>
/// The limits of the fields a user fills in. The services and the import enforce them, and the forms read them
/// here. The database columns were created for them: raising one beyond its column needs a schema migration.
/// </summary>
public static class DomainLimits
{
    /// <summary>The name of a project or a topic.</summary>
    public const int NameMaxLength = 100;

    /// <summary>The title of a task or a follow-up.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>The description of a project, a topic or a task.</summary>
    public const int DescriptionMaxLength = 20_000;

    /// <summary>The requester of a task.</summary>
    public const int RequesterMaxLength = 200;

    /// <summary>The description of a follow-up, which may hold a whole mail thread.</summary>
    public const int FollowUpDescriptionMaxLength = 500_000;

    public const int TagMaxLength = 40;
    public const int MaxTagsPerTask = 20;

    /// <summary>The earliest year a follow-up's date may have.</summary>
    public const int MinFollowUpYear = 1900;

    /// <summary>The latest year a follow-up's date may have.</summary>
    public const int MaxFollowUpYear = 2200;
}
