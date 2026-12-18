namespace Enigma.WorkTracker.Core.Domain;

/// <summary>
/// What a task or a follow-up is about; shown as an icon. Stored by name: never rename or remove a member.
/// </summary>
public enum ActivityKind
{
    /// <summary>No specific kind; the default.</summary>
    General = 0,
    Meeting,
    PhoneCall,
    Email,

    /// <summary>A chat or text message.</summary>
    Message,

    /// <summary>On site at a client.</summary>
    ClientVisit,
    Development,
    Bug,

    /// <summary>Fixing or maintaining equipment.</summary>
    Repair,
    Test,
    Review,
    Documentation,
    Research,
    Decision,

    /// <summary>A release, an installation, a delivery.</summary>
    Deployment,

    /// <summary>A quote, an order, an invoice, paperwork.</summary>
    Administrative,
    Training,

    /// <summary>Helping someone use something.</summary>
    Support,
    Planning,
}
