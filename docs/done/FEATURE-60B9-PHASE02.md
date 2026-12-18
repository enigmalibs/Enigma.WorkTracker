# FEATURE-60B9-PHASE02 — Windows publish and MSI scripts

## Summary

`packaging/windows/` now holds Enigma.GitClient's Windows packaging, adapted to this application:
`publish.ps1` / `publish.bat` publish a ReadyToRun Release build for win-x64 from any directory, and
`buildmsi.ps1` / `buildmsi.bat` build `artifacts\Enigma.WorkTracker.X.Y.Z.msi` in one step (checks,
`git clean -dxf`, publish, Enigma.Msi). The MSI installs "Enigma Work Tracker" per machine in
`%ProgramFiles%\Enigma Work Tracker` with desktop and program-menu shortcuts, under its own upgrade
code so later versions replace it. Enigma.Msi's worker is vendored beside the scripts, file for file
from GitClient. The README gained **Publish** and **Windows installer** sections.

## Files/modules touched

- Created: `packaging/windows/publish.ps1`, `publish.bat`, `buildmsi.ps1`, `buildmsi.bat`
- Created: `packaging/windows/Enigma.Msi.Worker/` (20 worker files and `README.md`)
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-60B9.md`

## Deviations & follow-ups

- Upgrade code, generated once with `[guid]::NewGuid()`: `9978568e-0f50-45da-956a-7cca6e4564be`. It is
  the product line's identity in Windows Installer and must never change.
- `buildmsi.ps1` was **not run**: it starts with `git clean -dxf`, which a run must not do. Its first MSI
  build is the user's (`docs/RELEASE.md`, FEATURE-50BD-PHASE03); it needs the WiX CLI
  (`dotnet tool install --global wix`).
- The worker README's first paragraph names this repository's MSI and says the copy is GitClient's;
  the rest (source tag 1.7.0, licences, refresh steps) applies unchanged.

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed.
- `powershell -ExecutionPolicy Bypass -File packaging\windows\publish.ps1`: exit 0;
  `src\Enigma.WorkTracker.Desktop\bin\Release\net10.0\win-x64\publish\` holds
  `Enigma.WorkTracker.Desktop.exe` and `app.ico`. `publish.bat` from `cmd`: exit 0, same folder.
- Launch check of the **published** executable: running after 8 s, no `Error` or `Fatal` entry.
- `[System.Management.Automation.Language.Parser]::ParseFile`: 0 errors for `buildmsi.ps1` and
  `publish.ps1`. All four scripts are ASCII (the manufacturer's e-acutes come from `[char]0x00E9`);
  the `.bat` files are CRLF, as `.gitattributes` keeps them.
- Profile fields checked by reading: `appName` "Enigma Work Tracker", `manufacturer` "Josué Clément",
  `scope` PerMachine, `installPath` `%ProgramFiles%\Enigma Work Tracker`, `msiFilename`
  `Enigma.WorkTracker.<version>`, both shortcuts to `[INSTALLDIR]\Enigma.WorkTracker.Desktop.exe` with
  `app.ico`, a new `productId` per build, the fixed `upgradeCode`.
- SHA-256 of the 20 worker files equal GitClient's.

## Documentation sweep

- `README.md`: new **Publish** and **Windows installer** sections; the **Project layout** `packaging/`
  row now lists `packaging/windows/`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Run `buildmsi.ps1` to prove it? | No: parse-check and read its profile | It runs `git clean -dxf`, forbidden in a run; the user builds the first MSI |
| Say where the data goes on uninstall? | One sentence in **Windows installer** | The data lives in `%APPDATA%`, which the MSI never touches |
