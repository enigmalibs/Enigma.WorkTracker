namespace Enigma.WorkTracker.Core.Settings;

/// <summary>How the navigation bar draws its entries.</summary>
public enum NavigationBarStyle
{
    /// <summary>A small icon; the name is in a tooltip.</summary>
    SmallIconWithTooltip,

    /// <summary>A small icon with the name beside it.</summary>
    SmallIconWithTitle,

    /// <summary>A large icon; the name is in a tooltip.</summary>
    LargeIconWithTooltip,

    /// <summary>A large icon with the name under it.</summary>
    LargeIconWithTitle,
}
