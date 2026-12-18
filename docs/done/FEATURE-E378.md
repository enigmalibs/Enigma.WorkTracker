# FEATURE-E378 — Pastel topic link on the dashboard

## Summary

- **The Dashboard's "Project › Topic" link is drawn in a softer blue.** It uses `#8AB4F8` in the dark
  theme and `#3A66B8` in the light theme, in place of the theme accent `#3574F0`.
- **New dictionary `Styles/AppColors.axaml`** for the application's own colours.
  - It holds one theme-scoped `Color` per variant, `WorkTrackerLinkColor`, and one
    `SolidColorBrush`, `WorkTrackerLinkBrush`.
  - It is merged in `App.axaml` after the library's `Fluent.axaml`.
- **The link keeps its colour when hovered and pressed.** The underline on hover is unchanged.
  `EnigmaAccentBrush` is not overridden: focus rings and accent buttons keep the accent.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/Styles/AppColors.axaml`

Modified:
- `src/Enigma.WorkTracker.Desktop/App.axaml`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml`
- `docs/roadmap.md`, `docs/plan/FEATURE-E378.md`

## Deviations & follow-ups

- None: the three steps were applied as written.
- **The colour was not checked by eye.** The launch check cannot drive the UI. Follow-up: open the
  Dashboard once in each theme.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| None | — | The plan fixed every value, key and location |

## Build/test evidence

Baseline (run-wide, taken on the run branch `feature/2026-12-18-feature-e378-plus-3` after the claim
commit `7ad5120`):
- `dotnet build`: 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 661, succeeded 588, failed 0, skipped 73 (tests that need a database server,
  Claude Code or a browser).
- The baseline is clean, so every dev of this run is held to the strict rule.

This dev, green on the first run with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings, 0 errors.
- `dotnet test`: total 661, succeeded 588, failed 0, skipped 73.
- **Launch check:** with `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, the app was still
  running after 8 s. It was stopped by id. The newest log has 0 `[ERR]`/`[FTL]` lines. The folder was
  removed.
- **Searches:**
  - `EnigmaAccentBrush` in `DashboardPageView.axaml`: no match.
  - `WorkTrackerLinkBrush` in `src/`: three lines, the definition and the two setters.
- **§7 sweep:** the README does not describe the link's colour; nothing to edit.
