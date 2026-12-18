# FEATURE-60B9 — App icon and packaging scripts

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-60b9-phase01-app-icon`, `feature/feature-60b9-phase02-windows-packaging`, `feature/feature-60b9-phase03-linux-packaging`
**Run:** feature/2026-12-18-cards-packaging-release

## Objective

Give Enigma.WorkTracker its icon (executable, windows, shortcuts, launcher) and the publish and
install scripts Enigma.GitClient has: a Windows publish and MSI build, and a Linux publish, install
and uninstall, all copied from GitClient's and adapted.

## Context & constraints

- The icon artwork (the user's own branding) is in `C:\Dev\EnigmaLibs\Branding\Apps\final3\work-tracker`:
  `enigma-work-tracker.ico`, `enigma-work-tracker.svg`, `enigma-work-tracker-small.svg`, and
  `png/enigma-work-tracker-<N>.png` for N = 16, 20, 24, 32, 40, 48, 64, 96, 128, 256.
- **Reference** (read, never modify): `C:\Dev\EnigmaLibs\Enigma.GitClient` —
  - `src/Enigma.GitClient.Desktop/Assets/app.ico` (= the branding `.ico`), `<ApplicationIcon>`,
    `<AvaloniaResource Include="Assets/**" />`, `<None Update="Assets/app.ico" CopyToOutputDirectory="PreserveNewest" TargetPath="app.ico" />`,
    `Icon="/Assets/app.ico"` on its windows;
  - `packaging/icon/*.svg` (the two SVG sources), `packaging/linux/icons/<id>-<N>.png` for the eight
    sizes 16, 24, 32, 48, 64, 96, 128, 256;
  - `packaging/windows/`: `publish.ps1`, `publish.bat`, `buildmsi.ps1`, `buildmsi.bat`,
    `Enigma.Msi.Worker/` (a committed build of Enigma.Msi's worker, with its README);
  - `packaging/linux/`: `publish.sh`, `install.sh`, `uninstall.sh`, `<id>.desktop.in`;
  - the README's *Publish*, *Windows installer* and *Install on Linux* sections, and `docs/RELEASE.md`.
- This repository already ignores `artifacts/` and `packaging/windows/Enigma.Msi.Worker/.wixsharp/`,
  marks `*.ico`, `*.png`, `*.dll`, `*.exe` binary, `*.sh` LF and `*.bat` CRLF.
- The application is `src/Enigma.WorkTracker.Desktop` (assembly `Enigma.WorkTracker.Desktop`,
  `net10.0`, `WinExe`). It references the ASP.NET Core shared framework (the assistant's MCP server):
  a framework-dependent build needs the **.NET 10 and ASP.NET Core 10** runtimes.
- Its data is in `%APPDATA%\Enigma.WorkTracker` / `~/.config/Enigma.WorkTracker`
  (`ENIGMA_WORKTRACKER_HOME` overrides it); uninstalling never touches it.
- A /vibe run may not run `git clean`: `buildmsi.ps1` (which starts with `git clean -dxf`) is never
  run by the run.

## Decisions

- Names: product "Enigma Work Tracker", Linux id `enigma-work-tracker`, MSI
  `artifacts\Enigma.WorkTracker.X.Y.Z.msi`, manufacturer "Josué Clément" (as GitClient), install
  folder `%ProgramFiles%\Enigma Work Tracker`, shortcuts on the desktop and in the program menu.
- The MSI's upgrade code is a GUID generated once, at build time, with `[guid]::NewGuid()`, and
  written as a constant in `buildmsi.ps1` with GitClient's "never change it" comment.
- The worker is copied as it is from GitClient's `packaging/windows/Enigma.Msi.Worker/` (Enigma.Msi
  1.7.0), its README adapted to name this repository's MSI.
- Linux icons: the eight sizes GitClient installs; 20 and 40 are not copied. No `app-256.png`: this
  application has no About dialog to show it.
- The Linux installer bundles the runtime by default, as GitClient's; `--framework-dependent` needs
  the .NET 10 and ASP.NET Core 10 runtimes.

## PHASE01 — Application icon

**Status:** DONE
**Branch:** `feature/feature-60b9-phase01-app-icon`

### Steps

1. Copy `enigma-work-tracker.ico` to `src/Enigma.WorkTracker.Desktop/Assets/app.ico`.
2. `Enigma.WorkTracker.Desktop.csproj`: `<ApplicationIcon>Assets/app.ico</ApplicationIcon>` (with
   GitClient's comment), `<AvaloniaResource Include="Assets/**" />`, and the `None Update` item that
   puts `app.ico` beside the executable in the build and publish output.
3. `Views/MainWindow.axaml`: `Icon="/Assets/app.ico"`. Any other `Window` in the project gets it too.
4. Copy the two SVGs to `packaging/icon/` and the eight PNGs to
   `packaging/linux/icons/enigma-work-tracker-<N>.png` (N = 16, 24, 32, 48, 64, 96, 128, 256),
   byte for byte (compare hashes).
5. `README.md`, **Project layout**: a `packaging/` row (the icon sources, then the scripts as the next
   phases add them).

### Acceptance criteria

- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no new failure.
- `src/Enigma.WorkTracker.Desktop/bin/Debug/net10.0/app.ico` exists after the build, and the built
  `.exe` carries an icon (`[System.Drawing.Icon]::ExtractAssociatedIcon` is not the default one, or
  the resource is visible with any reader at hand; else record how it was checked).
- The copied files' SHA-256 equal the branding files'.
- The launch check: start the Debug executable with `ENIGMA_WORKTRACKER_HOME` set to a new temporary
  folder, wait 8 s: still running; stop it; the newest log holds no `Error` or `Fatal` entry.

## PHASE02 — Windows publish and MSI scripts

**Status:** DONE
**Branch:** `feature/feature-60b9-phase02-windows-packaging`

### Steps

1. `packaging/windows/publish.ps1` and `publish.bat`: GitClient's, for `src\Enigma.WorkTracker.Desktop`,
   naming the application and saying the result needs the .NET 10 and ASP.NET Core 10 runtimes.
2. `packaging/windows/buildmsi.ps1` and `buildmsi.bat`: GitClient's, with the names of *Decisions*,
   the new upgrade code, `$Assembly = 'Enigma.WorkTracker.Desktop'`, and `Enigma.WorkTracker.X.Y.Z` as
   the MSI's name. Keep it ASCII (the `[char]0x00E9` trick) and keep every check before `git clean`.
3. `packaging/windows/Enigma.Msi.Worker/`: copy GitClient's folder (every file but `.wixsharp/`);
   adapt its README's first paragraph to this repository.
4. `README.md`: **Publish**, **Windows installer** sections as GitClient's, with this application's
   names, paths and runtime requirements (the .NET 10 and ASP.NET Core 10 runtimes; the assistant also
   needs Claude Code, as today's *Requirements* say).

### Acceptance criteria

- `packaging\windows\publish.ps1` runs and leaves
  `src\Enigma.WorkTracker.Desktop\bin\Release\net10.0\win-x64\publish\Enigma.WorkTracker.Desktop.exe`
  and `app.ico` beside it; the published executable passes the launch check.
- `buildmsi.ps1` parses (`[System.Management.Automation.Language.Parser]::ParseFile` reports no error)
  and is **not run** (it runs `git clean -dxf`); its profile fields are checked by reading.
- The worker files' hashes equal GitClient's.
- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no new failure.

## PHASE03 — Linux publish and install scripts

**Status:** TODO
**Branch:** `feature/feature-60b9-phase03-linux-packaging`

### Steps

1. `packaging/linux/publish.sh`: GitClient's, for `src/Enigma.WorkTracker.Desktop`.
2. `packaging/linux/install.sh` and `uninstall.sh`: GitClient's, with `APP_ID='enigma-work-tracker'`,
   `APP_EXE='Enigma.WorkTracker.Desktop'`, the product name, the data folder
   `~/.config/Enigma.WorkTracker` (or `ENIGMA_WORKTRACKER_HOME`), and:
   - no git requirement; instead a closing note that the assistant needs Claude Code (`claude` on the
     `PATH`), and the app works without it;
   - `--framework-dependent` says it needs the .NET 10 and ASP.NET Core 10 runtimes; sizes are given
     only if measured (`dotnet publish -r linux-x64` from Windows works for that), else left out;
   - the uninstaller drops GitClient's `FORMER_APP_EXE` (this application never had another name).
3. `packaging/linux/enigma-work-tracker.desktop.in`: `Name=Enigma Work Tracker`, a comment on what it
   does, `Icon=enigma-work-tracker`, `Categories=Office;ProjectManagement;`, keywords (tasks, projects,
   topics, follow-ups, timeline, reminders), `StartupWMClass=Enigma.WorkTracker.Desktop`.
4. The scripts are committed with the executable bit (`git update-index --chmod=+x`), LF endings.
5. `README.md`: an **Install on Linux** section as GitClient's, with this application's paths.

### Acceptance criteria

- `bash -n` passes on the three scripts; `install.sh --help` and `uninstall.sh --help` print their
  usage; `git ls-files -s packaging/linux/*.sh` shows mode `100755`.
- If the shell allows it: `install.sh --from <a linux-x64 publish>` with `XDG_DATA_HOME` and
  `XDG_BIN_HOME` in a temporary folder installs the tree, the entry and the eight icons, and
  `uninstall.sh` removes them; else record it as not run.
- `dotnet build` 0 warnings / 0 errors; `dotnet test`: no new failure.

## Out of scope

- A macOS bundle, a Flatpak, an AppImage, a self-contained MSI.
- An About dialog.
- Code signing.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How to build the MSI? | GitClient's `buildmsi.ps1` with the worker copied | "like done in Enigma.GitClient"; the profile is generated at each build, the upgrade code is a constant | A committed `msiProfiles/*.json`: a second way of doing what GitClient already settled |
| Which icon files? | `app.ico` in `Assets`, the two SVG sources, the eight Linux PNG sizes | GitClient's set | The 20 and 40 sizes: no consumer; `app-256.png`: GitClient's About dialog needs it, this app has none |
| Run `buildmsi.ps1` to check it? | No; parse it, run `publish.ps1` | It runs `git clean -dxf`, which a /vibe run may not run | Running it: deletes untracked files |
| Self-contained by default on Linux? | Yes, as GitClient | The machine then needs no .NET at all, and this app needs two runtimes | Framework-dependent by default |
| Desktop categories? | `Office;ProjectManagement;` | Freedesktop's registered categories for a work tracker | `Utility` |
