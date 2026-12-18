# FEATURE-B59D-PHASE01 — Display name Enigma Work Tracker

## Summary

The application now calls itself **Enigma Work Tracker** wherever the user sees or hears its name.
`Core/Diagnostics/ProductInformation.DisplayName` is the one source in code: the window's title reads
it with `x:Static`, and the Core storage errors and the Desktop messages interpolate it. The
assistant's texts (system prompt, `save_pdf` description, the file-tool error) say it literally, as
the prompt is plain text the model reads. The Windows executable's *File description* and *Product
name* (Task Manager, file properties) are now "Enigma Work Tracker" too, through `<Product>` in
`Directory.Build.props` and `<AssemblyTitle>` in the Desktop project.

The technical name `Enigma.WorkTracker` is untouched: the data folder, `ENIGMA_WORKTRACKER_HOME`,
assemblies, executable, MSI file name, mutex, `StartupWMClass`, namespaces, log lines and the
README's title.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Diagnostics/ProductInformation.cs`
- Created: `tests/Enigma.WorkTracker.Core.UnitTests/Diagnostics/ProductInformationTests.cs`
- Modified: `Directory.Build.props`, `src/Enigma.WorkTracker.Desktop/Enigma.WorkTracker.Desktop.csproj`
- Modified: `src/Enigma.WorkTracker.Core/Storage/Json/JsonFileCollection.cs`,
  `src/Enigma.WorkTracker.Core/Storage/Sql/SchemaMigrator.cs`
- Modified: `src/Enigma.WorkTracker.Assistant/AssistantSystemPrompt.cs`,
  `src/Enigma.WorkTracker.Assistant/Mcp/WorkTrackerMcpTools.cs`,
  `src/Enigma.WorkTracker.Assistant/Tools/AssistantFileToolService.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/MainWindow.axaml`,
  `src/Enigma.WorkTracker.Desktop/Views/Settings/StorageSettingsView.axaml`,
  `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs`,
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantFileAccessSettingsViewModel.cs`,
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs`,
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs`
- Modified (tests): `tests/Enigma.WorkTracker.Assistant.UnitTests/AssistantSystemPromptTests.cs`,
  `tests/Enigma.WorkTracker.Assistant.UnitTests/Tools/AssistantFileToolServiceTests.cs`,
  `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Json/JsonWorkTrackerStoreTests.cs`,
  `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Sql/SchemaMigratorTests.cs`
- Modified: `README.md` (opening sentence, database note), `docs/roadmap.md`, `docs/plan/FEATURE-B59D.md`

## Deviations & follow-ups

- Two more test files asserted the old wording and moved with it (`AssistantFileToolServiceTests`, the
  two "newer version of …" storage tests); the plan named only `AssistantSystemPromptTests`.
- `docs/RELEASE.md` §1 says "The application has no About dialog": PHASE02 makes that untrue and
  updates it.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Constant or literal in each string | The constant in Core and Desktop (interpolated, `const` where it was); literals in the assistant's prompt and tool texts | The prompt sections are `string.Format` templates and attribute arguments; braces there would mix with `{0}`/`{1}` |
| Where `<Product>` lives | `Directory.Build.props`, beside `<Version>` | The three projects ship as one product with one version |

## Build/test evidence

- Run baseline (run branch `feature/2026-12-18-display-name-about-release` at `178c674`, before this
  dev): `dotnet build Enigma.WorkTracker.slnx --no-incremental` 0 warnings / 0 errors;
  `dotnet test --solution Enigma.WorkTracker.slnx` 714 total, 638 passed, 76 skipped (database
  servers not configured), 0 failed. Later devs of this run cite this baseline.
- This dev: `dotnet build --no-incremental` 0 warnings / 0 errors; `dotnet test` 717 total, 641
  passed, 76 skipped, 0 failed. New: `ProductInformationTests` (3: the display name, the Linux desktop
  entry's `Name=`, the MSI's `$ProductName`).
- `git grep '"[^"]*Enigma\.WorkTracker[^"]*"' -- src`: only project references, the data folder, the
  mutex and the startup log line remain; no `.axaml` text says `Enigma.WorkTracker`.
- Launch check: the Debug exe, with a temporary `ENIGMA_WORKTRACKER_HOME`, was running after 8 s with
  the window title "Enigma Work Tracker"; `FileVersionInfo` reports *FileDescription* and
  *ProductName* "Enigma Work Tracker"; its log has no error.
- Documentation sweep: `README.md` prose updated (listed above); nothing else made stale.
