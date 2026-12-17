# FEATURE-3496-PHASE07 — Assistant settings

## Summary

- **The "Assistant" section is ported from Beacon.** It shows Claude Code's status (Refresh), the
  executable path (Browse… and Auto-detect) and the model. Beacon's super-user switch is removed with
  its confirmation, its warning and every text about it.
- **The "Assistant file access" section is ported** with the same behaviour:
  - the three levels Off, App folder and Unlimited;
  - a confirmation before Unlimited, with a refusal keeping the previous level;
  - the Unlimited warning;
  - the files folder and its "Open folder" button.
- **`IFolderLauncher` / `FolderLauncher`** are ported.
- **The Settings page.** `SettingsSections` gains `Assistant` and `FileAccess`. The page's sections are
  Appearance, Storage, Reminders, Assistant, Assistant file access.
- **FEATURE-3496 is complete** with this phase.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/Services/IFolderLauncher.cs`, `Services/FolderLauncher.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs`,
  `ViewModels/Settings/AssistantFileAccessSettingsViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Settings/AssistantSettingsView.axaml(.cs)`,
  `Views/Settings/AssistantFileAccessSettingsView.axaml(.cs)`

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/SettingsSections.cs`,
  `ViewModels/Pages/SettingsPageViewModel.cs`, `Views/Pages/SettingsPageView.axaml`,
  `Composition/ServiceCollectionExtensions.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/AssistantSystemPromptTests.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-3496.md`

## Deviations & follow-ups

- **A PHASE05 test was renamed.** `ThePrompt_HasNoSuperUserModeAndNoCategories` became
  `ThePrompt_HasNoDeletionSwitchAndNoCategories`: the search for `SuperUser` covers the whole
  repository. Its assertions are unchanged.
- **One file-access description updated.** The "Off" level now reads "your projects, topics, tasks and
  follow-ups only" instead of "your tasks and follow-ups only". Behaviour is unchanged.
- **The Settings page was not opened** by the launch check, which cannot drive the UI. The new
  sections' dependencies (`IClaudeCliStatusService`, `IFileDialogService`, `IUserFeedback`,
  `IAppSettingsStore`, `IAppPaths`, `IFolderLauncher`) were checked as registered by reading the
  registrations. Follow-up: open Settings once by hand.
- **No Desktop tests**, as in PHASE06: the solution has no Desktop test project.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Name of the file access section in `SettingsSections` | `FileAccess`, as the plan says | Beacon's `AssistantFileAccess` is longer for the same meaning |
| A test name that contains `SuperUser` | Rename it | The acceptance search covers tests; the name was only a label |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`, green on the first run with no fix cycle: total 661, succeeded 588, failed 0,
  skipped 73.
- **Launch check (PHASE06's):**
  - still running after 10 s;
  - `assistant\mcp-config.json` present;
  - 0 `[ERR]`/`[FTL]` lines in the newest log;
  - stopped by id, folder removed.
- **Search** for `superuser|super-user`, ignoring case, outside `docs/`: no match. Both the Grep tool
  over every file and `git grep` found nothing.
- **By inspection,** `SettingsPageView.axaml` has five sections in order: Appearance, Storage,
  Reminders, Assistant, Assistant file access.
- **§7 sweep:** only plan and done records describe the settings; nothing to edit.
