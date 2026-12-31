# FEATURE-93C4-PHASE02 — Avalonia 12.2.2 and the icons

## Summary

The Avalonia set goes from 12.1.4 to 12.2.2 as one, and Enigma.Icons.Avalonia from 1.0.0 to 1.1.1. The look is the
same to the pixel. One thing broke and was fixed: the buttons with an icon and a text had lost the name a screen
reader reads.

## Files/modules touched

- Modified: `Directory.Packages.props`; `src/Enigma.WorkTracker.Desktop/Controls/IconLabel.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-93C4.md`

## Packages

| Package(s) | Old | New | Licence |
|---|---|---|---|
| Avalonia, .Desktop, .Themes.Fluent, .Fonts.Inter, .Headless (tests), and the platform packages they bring | 12.1.4 | 12.2.2 | MIT |
| Enigma.Icons.Avalonia, Enigma.Icons.Phosphor, Enigma.Icons | 1.0.0 | 1.1.1 | MIT, own |
| Avalonia.BuildServices, MicroCom.Runtime (transitive) | 11.3.2, 0.11.6 | 12.0.0, 0.11.7 | MIT |

SkiaSharp and HarfBuzzSharp did not move.

## Deviations & follow-ups

- **Avalonia no longer names a button after its content's `ToString()`** (since 12.1.5, for a content that is a
  control): it takes the first text among the content's logical children, and a template's text is not one.
  `IconLabel` relied on `ToString()`, so "New project", "Import" and the like were read as nothing. It now has an
  automation name of its own, bound to its text; `ToString()` is gone. `IconLabelTests` caught it.
- `ToString()` stays on `StorageProviderOption` and `EditorOption`: they are data, not controls, and Avalonia still
  reads those by their string.
- Fluent 2, "an updated default theme" in the notes of 12.2, is not in `Avalonia.Themes.Fluent`: `<FluentTheme />`
  gives the same theme as before.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-93C4-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors, no `AVLN` line.
- Whole suite: 1334 total, 1226 passed, 108 skipped, 0 failed; one fix cycle (the first run had the `IconLabel`
  failure).
- Off-screen renders against 12.1.4, 20 views in Dark and Light, a context menu and two dialogs among them: 18 are
  identical, and the two of the expanded settings differ only by the random name of the folder they show.
- The Debug application on an empty temporary home: running after 9 s, no `[ERR]`, `[FTL]` or `[WRN]` line, nothing on
  stdout or stderr.
- `--vulnerable --include-transitive`: no vulnerable package in the 8 projects.

## Documentation sweep

- Nothing stale: no document names the Avalonia version. The release notes of 2.2.0 do, about 2.2.0.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How does an `IconLabel` give its name? | `AutomationProperties.Name`, bound to `Text` in the control | It is what a button asks its content for, and works before the template is applied | An automation peer of its own; a name on each button |
