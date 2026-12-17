# FEATURE-0F8A — Solution bootstrap & app shell

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-0f8a-phase01-solution-skeleton`, `feature/feature-0f8a-phase02-settings-store`, `feature/feature-0f8a-phase03-desktop-shell`
**Run:** feature/2026-12-17-feature-0f8a-plus-6

## Objective

Give Enigma.WorkTracker a buildable solution with the house configuration, the application folders and
settings file, and a desktop window with the navigation rail (Dashboard, Projects, Settings). After this
item the app starts, switches pages and remembers its theme. It holds no work data yet.

## Context & constraints

- Enigma.WorkTracker is a rework of Enigma.Beacon. Beacon lives in `C:\Dev\EnigmaLibs\Enigma.Beacon`
  and is the reference for everything that keeps its behaviour. **Never modify the Beacon repository.**
- The repository holds `README.md` (one line) and `docs/` only. Everything else is created here.
- Stack, fixed by Beacon: .NET 10 (`net10.0`), C# 14, `.slnx`, Central Package Management, Avalonia 12
  with `Enigma.Avalonia.Desktop` and `Enigma.Icons.Avalonia`, `CommunityToolkit.Mvvm` **without source
  generators**, `Microsoft.Extensions.Hosting`, Serilog, xUnit v3 on Microsoft Testing Platform.
- Build rule for every phase of every item: `dotnet build` at the repository root ends with
  **0 warnings and 0 errors**. `AVLN*` XAML warnings are not promoted to errors by the compiler: read
  the warning count.
- The Assistant projects are **not** created here; `FEATURE-3496` creates them.

### Porting rules

They apply to every step that says "port".

1. Copy the named file from Beacon to the same relative path, with `Enigma.Beacon` replaced by
   `Enigma.WorkTracker` in folder, project and file names.
2. Rename inside the file: namespace `Enigma.Beacon` → `Enigma.WorkTracker`; a type or member prefix
   `Beacon` → `WorkTracker` (`AddBeaconCore` → `AddWorkTrackerCore`); the text "Enigma.Beacon" or
   "Beacon" shown to the user → "Enigma.WorkTracker" or "WorkTracker"; `beacon` in file, log and mutex
   names → `worktracker`; the prefix `BEACON_` of environment variables → `WORKTRACKER_`.
3. Keep the behaviour, the XML documentation and the code style. Remove only what the step lists.
4. `using` directives stay at file scope, above the `namespace` line: inside a namespace that begins
   `Enigma.`, `Avalonia.X` would resolve against `Enigma.Avalonia`.
5. If a ported file needs a type that no phase so far provides, and the step does not say what to do,
   port that type's file too and name it under *Deviations & follow-ups* in the completion record.

## Decisions

- Solution name `Enigma.WorkTracker.slnx`; projects `Enigma.WorkTracker.Core`,
  `Enigma.WorkTracker.Desktop`, `Enigma.WorkTracker.Core.UnitTests` now; `Enigma.WorkTracker.Assistant`
  and its tests later. No Desktop test project (as Beacon): logic that needs tests lives in Core.
- Application home: `%APPDATA%\Enigma.WorkTracker`, overridden by the environment variable
  `ENIGMA_WORKTRACKER_HOME`. Sub-folders as Beacon: `data`, `assistant`, `files`, `logs`; settings in
  `settings.json`.
- Version `0.1.0`. No application icon yet: no `ApplicationIcon` in the csproj, no `Icon` on the window.
- The whole settings model is defined in PHASE02, including the sections that later items use, so the
  settings file has one definition and never changes shape.
- Pages: `Dashboard`, `Projects`, `Settings` (footer of the rail). The assistant strip and panel of
  Beacon's main window are left out here and added by `FEATURE-3496`.

## PHASE01 — Repo config & solution skeleton

**Status:** DONE
**Branch:** `feature/feature-0f8a-phase01-solution-skeleton`

### Steps

1. Copy these root files from Beacon unchanged: `.gitignore`, `.gitattributes`, `.editorconfig`,
   `global.json`, `LICENSE.md`, `Directory.Packages.props`.
2. Port `Directory.Build.props`. If it carries a `Version`, set `0.1.0`. Replace any "Beacon" in its
   product or description metadata.
3. Create `RELEASENOTES.md` as an empty file. Leave `README.md` as it is (`FEATURE-5D93` fills it).
4. Create `Enigma.WorkTracker.slnx` with the shape of `Enigma.Beacon.slnx`: a `/src/` folder holding
   `src/Enigma.WorkTracker.Core/Enigma.WorkTracker.Core.csproj` and a `/tests/` folder holding
   `tests/Enigma.WorkTracker.Core.UnitTests/Enigma.WorkTracker.Core.UnitTests.csproj`.
5. Port `src/Enigma.Beacon.Core/Enigma.Beacon.Core.csproj` to
   `src/Enigma.WorkTracker.Core/Enigma.WorkTracker.Core.csproj`. Keep its target framework, its csproj
   comment about the narrowed target, its `PackageReference` list and its `InternalsVisibleTo` entry
   (renamed). The project has no source file yet.
6. Port `tests/Enigma.Beacon.Core.UnitTests/Enigma.Beacon.Core.UnitTests.csproj` the same way.
7. Add `tests/Enigma.WorkTracker.Core.UnitTests/SmokeTests.cs`: one class `SmokeTests` with one
   `[Fact]` method `TestProject_Runs` whose body is `Assert.True(true);`. It exists so the test run is
   not empty; PHASE02 deletes it.

### Acceptance criteria

- `dotnet build` at the repository root: 0 warnings, 0 errors.
- `dotnet test` at the repository root: 1 test passed.
- `git status --short` lists only the files named above.
- No file contains the text "Beacon" (search the repository, `docs/` excluded).

## PHASE02 — App paths & settings store

**Status:** DONE
**Branch:** `feature/feature-0f8a-phase02-settings-store`

### Steps

All paths are under `src/Enigma.WorkTracker.Core/` unless they start with `tests/`.

1. Port `AppPaths.cs` (`IAppPaths`, `AppPaths`). `HomeEnvironmentVariable` becomes
   `"ENIGMA_WORKTRACKER_HOME"`; the default folder name becomes `"Enigma.WorkTracker"`.
2. Port `Settings/AppSettings.cs` unchanged in shape: `AppTheme { System, Light, Dark }` and
   `AppSettings { Theme, Storage, Reminders, Assistant }`.
3. Create `Settings/StorageSettings.cs` (do not port Beacon's):
   - `enum StorageProviderKind { Json, Sqlite, PostgreSql, SqlServer, MySql }`
   - `sealed record StorageSettings` with `StorageProviderKind Provider` (default `Json`),
     `string? JsonDirectory`, `string? ConnectionString`. XML doc on `ConnectionString`: one
     connection string for whichever database provider is selected, stored protected.
4. Create `Settings/ReminderSettings.cs`: `sealed record ReminderSettings` with `int DueSoonDays`
   (default `3`) and `int WaitingStaleDays` (default `7`). No `RecentMeetingDays`.
5. Port `Settings/AssistantFileAccess.cs` unchanged (`None`, `AppDirectory`, `Unlimited`).
6. Port `Settings/AssistantSettings.cs` **without** `SuperUserMode`: `string? ClaudeExecutablePath`,
   `string Model` (default `"opus"`), `AssistantFileAccess FileAccess` (default `None`).
7. Port `Settings/IAppSettingsStore.cs` and `Settings/JsonAppSettingsStore.cs`. Keep the behaviour:
   synchronous `Load()`, an invalid file renamed `settings.json.invalid-<timestamp>`, null sections
   replaced by defaults, atomic save, the `Changed` event.
8. Port `ServiceCollectionExtensions.cs` with `AddWorkTrackerCore(IAppPaths paths)`. Keep only the
   registrations of `IAppPaths`, `TimeProvider.System` and `IAppSettingsStore`. Remove every other
   registration and its `using` directives; `FEATURE-7CD8` PHASE04 adds them back.
9. Tests: port `tests/…/AppPathsTests.cs`, `tests/…/Settings/JsonAppSettingsStoreTests.cs`,
   `tests/…/Fakes/FakeAppSettingsStore.cs` and `tests/…/Fakes/FixedTimeProvider.cs`. Adapt the
   assertions to the settings model above (no `SqliteFilePath`, `PostgreSqlConnectionString`,
   `RecentMeetingDays`, `SuperUserMode`). Add one test: a settings file written with
   `Storage.Provider = SqlServer` and a connection string loads back equal.
10. Delete `tests/Enigma.WorkTracker.Core.UnitTests/SmokeTests.cs`.

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all tests pass, none skipped.
- `AppPaths.CreateDefault()` returns the folder named by `ENIGMA_WORKTRACKER_HOME` when it is set
  (covered by a test).
- A search for `SuperUserMode`, `SqliteFilePath`, `PostgreSqlConnectionString` and
  `RecentMeetingDays` in `src/` and `tests/` finds nothing.

## PHASE03 — Desktop shell & navigation

**Status:** TODO
**Branch:** `feature/feature-0f8a-phase03-desktop-shell`

### Steps

All paths are under `src/Enigma.WorkTracker.Desktop/`.

1. Port `Enigma.Beacon.Desktop.csproj`. Keep its `PackageReference` list. Remove `ApplicationIcon`,
   the `Assets` items and the `ProjectReference` to the Assistant project. Add the project to the
   `/src/` folder of `Enigma.WorkTracker.slnx`.
2. Port `Program.cs` (single instance per home folder; the mutex name starts with
   `Enigma.WorkTracker-`).
3. Port `App.axaml` and `App.axaml.cs`. Keep: the host built with `Host.CreateApplicationBuilder`, the
   Serilog rolling file (`logs/worktracker-.log`, 7 days), settings loaded before `host.Start()`, the
   three `RegisterHost` calls and the two `SetStorageProvider` calls before the window is shown, the
   theme applied at start. Remove the call that registers the assistant and the use of
   `StartupService`: after the window is shown, navigate to `AppPage.Dashboard`.
4. Port `Composition/ServiceCollectionExtensions.cs` (`AddEnigmaServices`, `AddWorkTrackerDesktop`).
   Register only the types this phase creates.
5. Port `Navigation/AppPage.cs` with the members `Dashboard`, `Projects`, `Settings`; port
   `Navigation/IPageNavigator.cs` and `Navigation/PageNavigator.cs` with three navigation items:
   Dashboard (`PhosphorIcon.BellRinging`), Projects (`PhosphorIcon.Folders`) and, in the footer,
   Settings (`PhosphorIcon.Gear`). `IPageNavigator` keeps `Initialize()` and `NavigateTo(AppPage)`;
   remove `OpenFollowUp` and `OpenAssistant` (later items add `OpenTopic` and `OpenAssistant`).
6. Port `Services/IThemeService.cs`, `Services/ThemeService.cs`, `Services/IUserFeedback.cs`,
   `Services/UserFeedback.cs`, `Styles/AppStyles.axaml`, `Views/LoadingCard.axaml(.cs)`,
   `ViewModels/Pages/IRefreshablePage.cs`.
7. Port `Views/MainWindow.axaml(.cs)` and `ViewModels/MainWindowViewModel.cs` **without** the
   assistant: no assistant strip, no assistant panel, no splitter, no `Ctrl+Shift+A`, no member that
   names an assistant type (the view model's constructor takes `INavigationService` only). Keep the
   navigation rail, the page host, `F5` for `IRefreshablePage` and the three host controls
   (`ContentDialog`, `Overlay`, `InfoBar`) as the last children of the root panel. Window title:
   `Enigma.WorkTracker`.
8. Port the Settings page: `ViewModels/Pages/SettingsPageViewModel.cs`,
   `Views/Pages/SettingsPageView.axaml(.cs)`, `ViewModels/Settings/SettingsSections.cs`,
   `ViewModels/Settings/AppearanceSettingsViewModel.cs`,
   `Views/Settings/AppearanceSettingsView.axaml(.cs)`. `SettingsSections` holds one member,
   `Appearance`; the page shows that one section.
9. Create two placeholder pages. Each view model derives from `ObservableObject` and implements
   `INavigationViewModel` and `IRefreshablePage` the way Beacon's page view models do, with a
   `RefreshCommand` (`AsyncRelayCommand`) that does nothing. Each view shows the page title
   (`Classes="page-title"`) and one caption line:
   - `ViewModels/Pages/DashboardPageViewModel.cs`, `Views/Pages/DashboardPageView.axaml(.cs)` —
     title "Dashboard", caption "Nothing to show yet."
   - `ViewModels/Pages/ProjectsPageViewModel.cs`, `Views/Pages/ProjectsPageView.axaml(.cs)` —
     title "Projects", caption "No project yet."

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: all tests pass.
- Launch check, in PowerShell from the repository root:
  ```powershell
  $env:ENIGMA_WORKTRACKER_HOME = Join-Path $env:TEMP 'worktracker-smoke'
  $app = Start-Process 'src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe' -PassThru
  Start-Sleep -Seconds 8
  $app.HasExited          # expected: False
  Stop-Process -Id $app.Id
  ```
  Then `$env:ENIGMA_WORKTRACKER_HOME\settings.json` or the `logs` folder exists, and the newest log
  file holds no Error or Fatal entry. Without a display, record the check as not run.
- By inspection of `PageNavigator.cs`: exactly three navigation items, Settings in the footer.
- By inspection of `MainWindow.axaml`: no element or binding names an assistant type.

## Out of scope

- Storage, work data, the real Dashboard and Projects pages, the assistant (later items).
- Application icon, installer, packaging.
- Localization: the UI is in English.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Rewrite from scratch or port Beacon? | Port file by file with fixed renaming rules | The architecture and the assistant experience are to stay; ported code is already tested | A clean-room rewrite: slower, and it loses Beacon's test coverage |
| Fork the Beacon repository? | New solution in this repository | The draft names a new project; the data model breaks compatibility anyway | A long-lived branch of Beacon: two products in one history |
| Which projects at bootstrap? | Core and its tests, Desktop in PHASE03; Assistant with `FEATURE-3496` | No empty project sits in the solution for five items | All five projects at once with placeholder tests |
| Where is the settings model defined? | Entirely in PHASE02 | One definition of `settings.json`; later items only read and write it | Adding a section per item: the file shape changes four times |
| Application home | `%APPDATA%\Enigma.WorkTracker`, override `ENIGMA_WORKTRACKER_HOME` | Same rule as Beacon; the override makes launch checks and tests safe | Sharing Beacon's folder: the two data models are incompatible |
| Assistant default model | `opus` alias, editable in settings | Same as Beacon; an alias follows the newest model of that family | A pinned model id (goes stale); an empty value (depends on the CLI default) |
| Desktop tests | None, as Beacon | The project has no UI test infrastructure and the draft asks for none | Adding Avalonia headless tests |
