namespace Enigma.WorkTracker.Core.Settings;

/// <summary>What is around the pages: the navigation bar, and what the title bar shows.</summary>
public sealed record ShellSettings
{
    public NavigationBarSide NavigationSide { get; init; } = NavigationBarSide.Left;

    public NavigationBarStyle NavigationStyle { get; init; } = NavigationBarStyle.SmallIconWithTooltip;

    public bool ShowIcon { get; init; } = true;

    public bool ShowTitle { get; init; } = true;

    public bool ShowThemeButton { get; init; } = true;

    public bool ShowAboutButton { get; init; } = true;

    public bool ShowSettingsButton { get; init; } = true;
}
