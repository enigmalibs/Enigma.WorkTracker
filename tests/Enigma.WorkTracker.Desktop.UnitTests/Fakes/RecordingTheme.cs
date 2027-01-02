using System;
using System.Collections.Generic;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Desktop.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IThemeService"/> that keeps what it was asked to apply, on a system whose theme the test sets.</summary>
public sealed class RecordingTheme : IThemeService
{
    /// <summary>The themes applied, in order.</summary>
    public List<AppTheme> Applied { get; } = [];

    /// <summary>What <see cref="AppTheme.System"/> shows; the system changes its mind through <see cref="ChangeSystem"/>.</summary>
    public bool SystemIsDark { get; set; }

    public bool IsDark => Applied is [.., not AppTheme.System] ? Applied[^1] == AppTheme.Dark : SystemIsDark;

    public event EventHandler? Changed;

    public void Apply(AppTheme theme)
    {
        Applied.Add(theme);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void ChangeSystem(bool isDark)
    {
        SystemIsDark = isDark;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
