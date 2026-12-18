# FEATURE-B59D — Display name and About dialog

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-b59d-phase01-display-name`, `feature/feature-b59d-phase02-about-dialog`
**Run:** feature/2026-12-18-display-name-about-release

## Objective

The application calls itself **Enigma Work Tracker** wherever the user sees or hears its name, in
place of the technical name `Enigma.WorkTracker`. It gains an **About dialog** built like
Enigma.GitClient's: the application's icon, its name, the running version, the build's short commit
and the copyright, with a single Close button, opened from the Settings page.

## Context & constraints

- Packaging already says "Enigma Work Tracker": the Linux desktop entry (`Name=`), `install.sh` /
  `uninstall.sh`, and the MSI (`buildmsi.ps1` `$ProductName`, install folder, shortcuts).
- The dotted name is shown to the user in:
  - `Desktop/Views/MainWindow.axaml`: `Title="Enigma.WorkTracker"` (title bar, taskbar);
  - `Desktop/Views/Settings/StorageSettingsView.axaml`: the data-folder placeholder;
  - `Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs`: `NoDataNotice`;
  - `Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs`: `OtherLoginText`;
  - `Desktop/ViewModels/Settings/AssistantFileAccessSettingsViewModel.cs`: the app-folder description;
  - `Desktop/ViewModels/Settings/StorageSettingsViewModel.cs`: the restart question and its error;
  - `Core/Storage/Json/JsonFileCollection.cs` and `Core/Storage/Sql/SchemaMigrator.cs`: the
    "created by a newer version of …" storage errors (shown at startup);
  - `Assistant/AssistantSystemPrompt.cs` (the assistant introduces itself and names "the … folder"),
    `Assistant/Mcp/WorkTrackerMcpTools.cs` (a tool description) and
    `Assistant/Tools/AssistantFileToolService.cs` (a tool error): what the assistant relays;
  - the Windows exe's *File description* and *Product name* (Task Manager, the file's properties):
    the SDK defaults them to the assembly name, `Enigma.WorkTracker.Desktop`;
  - `README.md` prose (the opening sentence, the database note).
- The technical name stays: the data folder (`%APPDATA%\Enigma.WorkTracker`,
  `~/.config/Enigma.WorkTracker`), `ENIGMA_WORKTRACKER_HOME`, assembly / exe / MSI file names, the
  single-instance mutex, the Linux `StartupWMClass`, log lines, namespaces, the README's title (the
  repository's name). Changing them would move every user's data or break installed shortcuts.
- `AssistantSystemPromptTests` asserts "inside the Enigma.WorkTracker folder {Root}".
- Enigma.GitClient's About (the model to follow): `Core/Diagnostics/ProductInformation` (`DisplayName`,
  `Version`, `BuildSha`, `Copyright` read from the assembly), `Core/Diagnostics/ProductVersion`
  (splits `X.Y.Z+<sha>`, 7-character SHA, falls back to the assembly version, then `0.0.0`),
  `Desktop/ViewModels/Dialogs/AboutViewModel`, `Desktop/Views/Dialogs/AboutView.axaml` (380 wide, the
  96 px icon from `Assets/app-256.png`, name, `Version X`, a selectable `Build <sha>` line hidden
  without a SHA, copyright hidden when empty), `Desktop/Services/AboutDialogService`
  (`IContentDialogService`; no title, no icon, `Close` only, `DefaultButton.Close`), opened from a
  Settings button "About Enigma Git Client".
- WorkTracker: `HostDialog` is a `ContentDialog` (min 420, max 900 × 720); services are registered in
  `Desktop/Composition/ServiceCollectionExtensions.AddWorkTrackerDesktop`; ViewModels derive from
  `ObservableObject`; `SettingsPageViewModel` takes `SettingsSections` (house limit: four constructor
  dependencies). The 256 px icon exists as `packaging/linux/icons/enigma-work-tracker-256.png`.
- No Desktop test project; Core and Assistant tests are xUnit v3 on Microsoft.Testing.Platform.
  `TreatWarningsAsErrors` and `EnforceCodeStyleInBuild` are on.

## Decisions

- `Core/Diagnostics/ProductInformation.DisplayName = "Enigma Work Tracker"` is the one source in code;
  XAML reads it with `x:Static`.
- Every product-name mention shown to the user changes; "the Enigma.WorkTracker folder" becomes "the
  Enigma Work Tracker folder" (the application's folder, its path is always given beside it).
- `Directory.Build.props` gains `<Product>Enigma Work Tracker</Product>`; the Desktop project gains
  `<AssemblyTitle>Enigma Work Tracker</AssemblyTitle>` (the exe's file description).
- The About dialog is opened from an **About** card at the end of the Settings page, holding an
  "About Enigma Work Tracker" button (a button, not a command-mode card, so it works from the keyboard).

## PHASE01 — Display name Enigma Work Tracker

**Status:** DONE
**Branch:** `feature/feature-b59d-phase01-display-name`

### Steps

1. `Core/Diagnostics/ProductInformation.cs`: a static class with `public const string DisplayName =
   "Enigma Work Tracker";` and its doc (the name as shown; the technical name `Enigma.WorkTracker`
   stays for folders, files and identifiers).
2. `MainWindow.axaml`: `Title="{x:Static core:ProductInformation.DisplayName}"`.
3. The strings listed under *Context*: "Enigma.WorkTracker" → "Enigma Work Tracker" where it names the
   product (UI texts, storage errors, the assistant's prompt, tool description and tool error).
4. `Directory.Build.props`: `<Product>Enigma Work Tracker</Product>`; Desktop csproj:
   `<AssemblyTitle>Enigma Work Tracker</AssemblyTitle>`.
5. `README.md`: the prose mentions (line 3, the database note); paths and project names unchanged.
6. Tests:
   - `AssistantSystemPromptTests`: the folder sentence in the new wording;
   - Core `ProductInformationTests`: `DisplayName` is "Enigma Work Tracker";
   - Core drift guard: the desktop entry's `Name=` and `buildmsi.ps1`'s `$ProductName` equal
     `ProductInformation.DisplayName` (files found by walking up to `Enigma.WorkTracker.slnx`).

### Acceptance criteria

- The window title is "Enigma Work Tracker".
- `git grep '"[^"]*Enigma\.WorkTracker[^"]*"' -- src` finds only paths, identifiers and log lines; no
  `.axaml` text attribute says `Enigma.WorkTracker`.
- The built `Enigma.WorkTracker.Desktop.exe` reports *File description* and *Product name*
  "Enigma Work Tracker".
- The data folder, the exe name and every path are unchanged.
- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no failure the run's baseline did not have.

## PHASE02 — About dialog

**Status:** TODO
**Branch:** `feature/feature-b59d-phase02-about-dialog`

### Steps

1. `Core/Diagnostics/ProductVersion.cs`: GitClient's record struct (`From(informational, fallback)`,
   `Unknown = "0.0.0"`, 7-character SHA).
2. `ProductInformation`: `Version`, `BuildSha` (from this assembly's
   `AssemblyInformationalVersionAttribute`, falling back to the assembly version) and `Copyright`
   (`AssemblyCopyrightAttribute`, trimmed, empty when absent).
3. `Desktop/Assets/app-256.png`: a copy of `packaging/linux/icons/enigma-work-tracker-256.png`.
4. `Desktop/ViewModels/Dialogs/AboutViewModel.cs`: `DisplayName`, `Version`, `BuildSha`,
   `HasBuildSha`, `Copyright`, `HasCopyright`; a parameterless constructor over `ProductInformation`
   and one over given values.
5. `Desktop/Views/Dialogs/AboutView.axaml(.cs)`: GitClient's layout and styles (Enigma brushes).
6. `Desktop/Services/AboutDialogService.cs`: `IAboutDialogService.ShowAsync()` over
   `IContentDialogService` — no title, no icon, `CloseButtonText = "Close"`, `DefaultButton.Close`;
   registered as a singleton.
7. `SettingsPageViewModel` takes `IAboutDialogService`, exposes `OpenAboutCommand`
   (`AsyncRelayCommand`); `SettingsPageView.axaml` ends with an **About** `SettingsCard` (Info icon,
   description "Version, build and copyright") holding a button "About Enigma Work Tracker" with the
   same automation name.
8. Tests (Core): `ProductVersionTests` (split, SHA shortening, fallbacks, `Unknown`);
   `ProductInformationTests` (version non-empty with no `+`, copyright is the stamped one).

### Acceptance criteria

- The Settings page ends with an About card; its button opens a dialog showing the 96 px icon,
  "Enigma Work Tracker", "Version 1.1.0" (the build's version), a "Build <7-char sha>" line when the
  build recorded a revision, and the copyright; one Close button closes it; Escape closes it.
- No build line without a revision; no copyright line without a notice.
- The button is reachable with Tab and has the automation name "About Enigma Work Tracker".
- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no failure the run's baseline did not have.

## Out of scope

- Renaming the technical name (folders, assemblies, exe, MSI file name, namespaces, repository).
- Rewriting earlier release notes.
- A Desktop test project (headless Avalonia) for the dialog.
- Credits / third-party licence list, links, an "update available" check in the About dialog.
- Changing the copyright holder.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How far the rename reaches | Every product-name mention the user sees or hears: UI, messages, storage errors, the assistant's self-description and tool texts, the exe's file description and product name, README prose | "Where visible to the user"; the assistant relays its texts; Task Manager shows the file description | Only the window title; renaming everything |
| The technical name | Unchanged (folders, env var, exe, assemblies, MSI file, mutex, WM class, logs, README title) | It moves every user's data and breaks shortcuts; GitClient's FEATURE-3988 drew the same line | A global search-and-replace |
| "the Enigma.WorkTracker folder" | "the Enigma Work Tracker folder" | It names the application's folder (which `ENIGMA_WORKTRACKER_HOME` can move), and its path is always shown beside it | Keeping the dotted name as if it were a path |
| One source of the name | `Core/Diagnostics/ProductInformation.DisplayName` | GitClient's shape; XAML reads it with `x:Static`, tests assert it | Literals in each file |
| Where About opens from | A button in an About card at the end of Settings | GitClient's Settings button; WorkTracker has no toolbar, and a rail item would navigate instead of opening a dialog | A command-mode card (pointer only); an Info rail item; F1 |
| About contents | GitClient's: icon, name, version, build SHA, copyright, Close | "Like done in Enigma.GitClient" | Adding credits or links (gold-plating) |
| Tests | Core tests only, plus a drift guard on the packaging name | No Desktop test project; the run adds no test infrastructure | A headless Avalonia test project |
| Phases | Two: the name, then the dialog | Two independent, reviewable commits; the dialog reads the name | One commit for both |
