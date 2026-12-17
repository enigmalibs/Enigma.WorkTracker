# FEATURE-0F8A-PHASE03 — Desktop shell & navigation

## Summary

Ported Beacon's Avalonia desktop shell without the assistant: the single-instance `Program`, the
hosted `App` (Serilog rolling file `logs/worktracker-.log`, settings loaded before `host.Start()`, the
theme applied at start), the main window with the navigation rail (Dashboard, Projects, Settings in
the footer), F5 refresh and the three host controls, the Settings page with its Appearance section,
and placeholder Dashboard and Projects pages. After the window opens the app navigates to the
Dashboard. This completes FEATURE-0F8A.

## Files/modules touched

Created (all under `src/Enigma.WorkTracker.Desktop/`):
- `Enigma.WorkTracker.Desktop.csproj`, `Program.cs`, `App.axaml`, `App.axaml.cs`
- `Composition/ServiceCollectionExtensions.cs`
- `Navigation/AppPage.cs`, `IPageNavigator.cs`, `PageNavigator.cs`
- `Services/AppRestart.cs`, `IThemeService.cs`, `ThemeService.cs`, `IUserFeedback.cs`, `UserFeedback.cs`
- `Styles/AppStyles.axaml`, `Views/LoadingCard.axaml(.cs)`, `Views/MainWindow.axaml(.cs)`
- `ViewModels/MainWindowViewModel.cs`, `ViewModels/Pages/IRefreshablePage.cs`,
  `DashboardPageViewModel.cs`, `ProjectsPageViewModel.cs`, `SettingsPageViewModel.cs`
- `ViewModels/Settings/SettingsSections.cs`, `AppearanceSettingsViewModel.cs`
- `Views/Pages/DashboardPageView.axaml(.cs)`, `ProjectsPageView.axaml(.cs)`, `SettingsPageView.axaml(.cs)`
- `Views/Settings/AppearanceSettingsView.axaml(.cs)`

Modified: `Enigma.WorkTracker.slnx` (Desktop in `/src/`), `docs/roadmap.md`, `docs/plan/FEATURE-0F8A.md`.

## Deviations & follow-ups

- Porting rule 5: `Program.cs` needs `AppRestart.RestartedArgument` (a restarted instance waits for the
  previous one's lock), so `Services/AppRestart.cs` was ported now. It is a static class with no
  registration; FEATURE-7CD8 PHASE05 only has to use it.
- The Desktop csproj keeps Beacon's `FrameworkReference` to `Microsoft.AspNetCore.App` (it was not in
  the step's removal list, and it supplies `Microsoft.Extensions.Hosting`). The app therefore already
  needs the ASP.NET Core runtime, which the assistant (FEATURE-3496) needs anyway.
- `MainWindow.axaml.cs` keeps only `InitializeComponent`: all of Beacon's code-behind sized and focused
  the assistant panel. FEATURE-3496 PHASE06 restores it.
- `SettingsPageViewModel.OnAppearingAsync` no longer refreshes the Claude Code status (no assistant
  section yet).
- `AppStyles.axaml` is ported unchanged, including the `Button.category-row` style, which nothing uses
  yet.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Keep the ASP.NET Core framework reference before the assistant exists? | Keep | The step lists what to remove and this is not in it; it also provides the hosting package |
| Placeholder caption style | `TextBlock.caption` under the `page-title` | The existing style for secondary text |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 18, succeeded 18, failed 0, skipped 0.
- Launch check (plan script, `ENIGMA_WORKTRACKER_HOME=%TEMP%\worktracker-smoke`): `HasExited` False
  after 8 s; the home folder holds `data`, `assistant`, `files`, `logs`; the log
  `worktracker-20261217.log` has 6 lines, none at Error or Fatal (last: "Enigma.WorkTracker started.").
- `PageNavigator.cs`: three `Add` calls — Dashboard, Projects, Settings (`footer: true`).
- `MainWindow.axaml`: no element or binding names an assistant type.
- Search for "Beacon" in `src/` and `tests/`: no match.
