using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Applies the application theme.</summary>
public interface IThemeService
{
    void Apply(AppTheme theme);
}
