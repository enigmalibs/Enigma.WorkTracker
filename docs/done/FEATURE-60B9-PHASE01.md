# FEATURE-60B9-PHASE01 — Application icon

## Summary

The application has its icon, copied from the branding set
(`Branding/Apps/final3/work-tracker`) the way Enigma.GitClient ships its own: `app.ico` is the Windows
executable's icon (`<ApplicationIcon>`), an Avalonia resource that `MainWindow` shows on every platform
(`Icon="/Assets/app.ico"`), and a file beside the executable in the build and publish output for
shortcuts and installers. The two SVG sources sit in `packaging/icon/`, and the eight Linux launcher
sizes in `packaging/linux/icons/`, ready for the packaging phases.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Assets/app.ico`
- Created: `packaging/icon/enigma-work-tracker.svg`, `packaging/icon/enigma-work-tracker-small.svg`
- Created: `packaging/linux/icons/enigma-work-tracker-{16,24,32,48,64,96,128,256}.png`
- Modified: `src/Enigma.WorkTracker.Desktop/Enigma.WorkTracker.Desktop.csproj`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/MainWindow.axaml`
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-60B9.md`

## Deviations & follow-ups

- The 20- and 40-px PNGs of the branding set are not copied: GitClient's Linux set is the eight
  hicolor sizes, which the install script of PHASE03 installs.
- No `app-256.png`: GitClient uses one for its About dialog, which this application does not have.

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed.
- `src/Enigma.WorkTracker.Desktop/bin/Debug/net10.0/app.ico` exists (19 891 bytes) after the build.
- `[System.Drawing.Icon]::ExtractAssociatedIcon` on the built `Enigma.WorkTracker.Desktop.exe` returns
  the work-tracker artwork (saved as a PNG and checked), not the default executable icon.
- SHA-256 of every copied file equals the branding file's (the `.ico`, both SVGs, the eight PNGs).
- Launch check (the window loads `/Assets/app.ico` at startup): running after 8 s, no `Error` or
  `Fatal` entry.

## Documentation sweep

- `README.md`, **Project layout**: a `packaging/` row (icon sources and Linux icons).

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Which PNG sizes for Linux? | The eight hicolor sizes GitClient installs | The 20 and 40 px frames are Windows sizes, unused by a desktop entry |
