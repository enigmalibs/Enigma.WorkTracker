using System;
using Avalonia;
using Avalonia.Styling;
using Enigma.WorkTracker.Core.Settings;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Sets <see cref="Application.RequestedThemeVariant"/> from an <see cref="AppTheme"/>.</summary>
public sealed class ThemeService : IThemeService, IDisposable
{
    private readonly Application? _application = Application.Current;

    public ThemeService()
    {
        if (_application is not null)
        {
            _application.ActualThemeVariantChanged += OnActualThemeVariantChanged;
        }
    }

    public event EventHandler? Changed;

    public bool IsDark => _application?.ActualThemeVariant == ThemeVariant.Dark;

    public void Apply(AppTheme theme)
    {
        if (_application is null)
        {
            return;
        }

        _application.RequestedThemeVariant = theme switch
        {
            AppTheme.Light => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }

    public void Dispose()
    {
        if (_application is not null)
        {
            _application.ActualThemeVariantChanged -= OnActualThemeVariantChanged;
        }
    }

    private void OnActualThemeVariantChanged(object? sender, EventArgs e) => Changed?.Invoke(this, EventArgs.Empty);
}
