# FEATURE-60B9-PHASE03 — Linux publish and install scripts

## Summary

`packaging/linux/` now holds Enigma.GitClient's Linux packaging, adapted: `publish.sh` publishes a
ReadyToRun Release build for linux-x64; `install.sh` builds (or takes `--from` a published folder) and
installs the application for the current user into the XDG folders (the tree, an
`enigma-work-tracker` launcher symlink, the desktop entry and the eight hicolor icons), upgrading in
place; `uninstall.sh` removes exactly those. The desktop entry files the application under
Office / Project management with `StartupWMClass=Enigma.WorkTracker.Desktop`. Where GitClient warns
about a missing git, the installer notes that the assistant needs Claude Code (`claude`) and that the
rest works without it. The README gained **Install on Linux** and a Linux row in **Publish**.

## Files/modules touched

- Created: `packaging/linux/publish.sh`, `install.sh`, `uninstall.sh` (mode 100755)
- Created: `packaging/linux/enigma-work-tracker.desktop.in`
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-60B9.md`

## Deviations & follow-ups

- Sizes measured, not copied: `dotnet publish -r linux-x64` gives 149.6 MB self-contained and 45.7 MB
  framework-dependent (the ASP.NET Core runtime is part of the bundle), so the help and the README say
  about 150 MB and 46 MB.
- The uninstaller has no `FORMER_APP_EXE` (this application never had another launcher name), and
  names the data folder from `ENIGMA_WORKTRACKER_HOME` when it is set.
- The `--rid` default and the launcher's terminal hint lost GitClient's `<repository>` argument; this
  application takes none.
- Not tested on a Linux machine; Windows remains the main platform (README **Requirements** unchanged).

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed.
- `bash -n` passes on the three scripts; `install.sh --help` and `uninstall.sh --help` print their usage.
- `git ls-files -s packaging/linux/*.sh`: mode `100755` for all three; LF endings.
- `bash packaging/linux/publish.sh` (from Git Bash on Windows): exit 0; the linux-x64 publish folder
  holds the `Enigma.WorkTracker.Desktop` launcher and `app.ico`.
- `install.sh --from <a self-contained linux-x64 publish>` with `XDG_DATA_HOME` / `XDG_BIN_HOME` in a
  scratch folder (Git Bash): exit 0; the tree, the desktop entry (Exec quoted, no `DOTNET_ROOT` pin as
  the runtime is bundled) and the eight icons written; a second run replaced the tree in place.
  `uninstall.sh` then removed the tree, the entry and the eight icons, and a second run reported
  nothing to remove. Limit of the environment: Windows refused native symlinks, so Git Bash's `ln -s`
  made a copy, which the uninstaller rightly left (it removes only a symlink into the install folder).

## Documentation sweep

- `README.md`: **Install on Linux** section; **Publish** gains the Linux row; the **Project layout**
  `packaging/` row lists `packaging/linux/`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Sizes in the help text | Measured on a linux-x64 publish | GitClient's figures are another application's |
| Desktop entry category | `Office;ProjectManagement;` | Its closest freedesktop categories |
