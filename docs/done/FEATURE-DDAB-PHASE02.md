# FEATURE-DDAB-PHASE02 — The main window is the shell

## Summary

The main window derives from the library's `ShellWindow`. It draws its own title bar, with the application's icon and
title on the left, and has a narrow navigation rail on the left whose entries show their name in a tooltip. The page,
the assistant's strip and its panel are the window's content, as before.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/ShellTests.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/`: `App.axaml.cs`, `Views/MainWindow.axaml`, `Views/MainWindow.axaml.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Headless/HeadlessShell.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-DDAB.md`

## Deviations & follow-ups

- None against the plan.
- **To check on Windows**, which neither this build nor the library's authors have done: the title bar's dragging,
  double click and snap layouts, and the window's buttons.
- The rounded corners and the shadow cannot be seen in an off-screen render; only the property is tested.

## Build/test evidence

- Baseline: see `FEATURE-DDAB-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors, no `AVLN` line.
- Whole suite: 1338 total, 1230 passed, 108 skipped, 0 failed. 4 tests added: what the shell has and has not, the rail
  and the navigation following each other, the assistant beside the page at two window widths, and the two shortcuts.
- Off-screen renders in Dark and Light: the Dashboard, the assistant and a dialog were looked at.

## Documentation sweep

- Nothing stale: the README does not describe the window's frame or its navigation.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The title bar's picture | The 256-pixel PNG of the About view | Which frame is picked out of an `.ico` is unspecified | `app.ico` |
| The assistant's width | Computed from the content's width | It holds for a rail on any side and of any width | Subtracting the rail's width, which is wrong for a rail at the top |
