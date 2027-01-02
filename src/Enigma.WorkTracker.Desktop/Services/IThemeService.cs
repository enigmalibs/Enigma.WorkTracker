using System;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Applies the application theme, and tells which one is on screen.</summary>
public interface IThemeService
{
    /// <summary>Whether the dark theme is on screen: chosen, or the system's when the system decides.</summary>
    bool IsDark { get; }

    /// <summary>Raised when <see cref="IsDark"/> may have changed, by <see cref="Apply"/> or by the system.</summary>
    event EventHandler? Changed;

    void Apply(AppTheme theme);
}
