# Release runbook

Reusable checklist for cutting a new **Enigma.WorkTracker** version.

Replace `X.Y.Z` with the version being released (e.g. `1.1.0`) throughout. The version lives in
`Directory.Build.props` (`<Version>`) and covers the whole solution: `Enigma.WorkTracker.Core`,
`Enigma.WorkTracker.Assistant` and `Enigma.WorkTracker.Desktop` ship as one application, so they never
carry separate numbers.

**Nothing here is published to NuGet.** No project has a `PackageId`, so there is no `pack` step, no
`nuget push`, and no package metadata to keep in order. What a release produces is a tag on `main`
and, for whoever wants it, an installed application. Steps 5 and 6 replace what would be the
pack-and-push steps for a library.

## 1. Pre-release checks

Run from the repository root, on the branch that will be merged:

- [ ] `<Version>X.Y.Z</Version>` set in `Directory.Build.props`.
- [ ] `RELEASENOTES.md` has a top `X.Y.Z` section, dated, describing the release (newest first).
- [ ] The README's *what's new* line reflects `X.Y.Z`.
- [ ] Clean, warning-free build:
      ```bash
      dotnet build Enigma.WorkTracker.slnx -c Release
      ```
- [ ] Full test suite green (the two `*.IntegrationTests` projects, which need a database server, Claude
      Code or a browser, are skipped unless turned on, as the README's *Tests that need something
      external* says):
      ```bash
      dotnet test --solution Enigma.WorkTracker.slnx -c Release
      ```
- [ ] The build carries `X.Y.Z`. Read the version off the build, which prints it with the commit the
      build was cut from, `X.Y.Z+<sha>` (the running app shows the same in Settings › About):
      ```powershell
      [System.Diagnostics.FileVersionInfo]::GetVersionInfo("$PWD\src\Enigma.WorkTracker.Core\bin\Release\net10.0\Enigma.WorkTracker.Core.dll").ProductVersion
      ```
      ```bash
      strings src/Enigma.WorkTracker.Core/bin/Release/net10.0/Enigma.WorkTracker.Core.dll | grep -m1 -o 'X\.Y\.Z+[0-9a-f]*'
      ```

## 2. Merge into `develop`, then into `main`

Work is integrated on `develop`; `main` is the default branch and carries the releases:

```bash
git switch develop
git merge --no-ff <release-branch>
git switch main
git merge --no-ff develop
```

## 3. Tag the release

The first release sets the convention: **bare `X.Y.Z`**, no `v` prefix. Run `git tag` before tagging
a later release and match what you find.

```bash
git tag X.Y.Z
```

## 4. Push

Once the repository has a remote:

```bash
git push origin develop main
git push origin X.Y.Z
```

## 5. Publish the application

A release build for a specific platform, with the .NET runtimes bundled so the result runs on a
machine that has no .NET installed:

```bash
dotnet publish src/Enigma.WorkTracker.Desktop -c Release -r linux-x64 --self-contained true -o ./artifacts
```

Substitute the runtime identifier for the target platform: `linux-arm64`, `win-x64`.

**Always pass `-r`.** A publish with no runtime identifier carries the Skia and HarfBuzz natives for
*every* platform in a `runtimes/` tree; with one, the natives sit beside the assemblies and the
linux-x64 result is about 150 MB self-contained, or 46 MB against the installed .NET 10 and ASP.NET
Core 10 runtimes (`--self-contained false`).

The publish scripts run that publish from any directory, compiled ReadyToRun, against the installed
runtimes: `packaging/windows/publish.ps1` and `publish.bat` for `win-x64`, `packaging/linux/publish.sh`
for `linux-x64`.

```powershell
packaging\windows\publish.ps1
# Under Windows PowerShell's default execution policy, which refuses local scripts:
powershell -ExecutionPolicy Bypass -File packaging\windows\publish.ps1
# Or, from a cmd prompt, with no execution policy involved:
packaging\windows\publish.bat
```

```bash
packaging/linux/publish.sh
```

The result is in `src/Enigma.WorkTracker.Desktop/bin/Release/net10.0/<rid>/publish/`, with the
application icon beside the executable as `app.ico`.

## 6. Install it

On Linux, the installer does the publish and the installation in one step, and is what puts the
application in the desktop launcher:

```bash
packaging/linux/install.sh              # --help lists the options
```

It writes only under `$HOME`:

| What | Where |
|---|---|
| the application | `~/.local/share/enigma-work-tracker` |
| the launcher symlink | `~/.local/bin/enigma-work-tracker` |
| the desktop entry, "Enigma Work Tracker" | `~/.local/share/applications/enigma-work-tracker.desktop` |
| the icon, eight sizes | `~/.local/share/icons/hicolor/<N>x<N>/apps/enigma-work-tracker.png` |

`packaging/linux/uninstall.sh` removes exactly those and leaves the data in
`~/.config/Enigma.WorkTracker` (or in `ENIGMA_WORKTRACKER_HOME`) alone.

On Windows, build the MSI and install it. Building it needs the WiX CLI
(`dotnet tool install --global wix`; WiX 7 also asks once for `wix eula accept wix7`):

```powershell
packaging\windows\buildmsi.ps1          # or buildmsi.bat from a cmd prompt
```

It runs `git clean -dxf` first, which deletes every file git does not track. Commit or move anything
new before running it. Then it publishes (step 5) and packages the result with Enigma.Msi into
`artifacts\Enigma.WorkTracker.X.Y.Z.msi`, beside the `.msipkg.json` profile it was built from.

| What | Where |
|---|---|
| the application, for all users | `%ProgramFiles%\Enigma Work Tracker` |
| the shortcuts, "Enigma Work Tracker" | the desktop and the program menu |
| the entry in *Installed apps* | "Enigma Work Tracker", publisher "Josué Clément" |

The installed application needs the .NET 10 and ASP.NET Core 10 runtimes. Installing it replaces an
earlier version installed from an MSI, and uninstalling it from *Installed apps* leaves
`%APPDATA%\Enigma.WorkTracker` (the data, the settings, the logs) alone.

## 7. Post-release verification

- [ ] **Enigma Work Tracker** appears in the application launcher, with its icon, and starts when
      clicked. A launcher starts a process from a bare environment, so this is not the same test as
      starting it from a terminal: check the launcher, not just the shell.
- [ ] On Windows, after installing the MSI, *Installed apps* lists one **Enigma Work Tracker**, at
      `X.Y.Z`, and the desktop and program-menu shortcuts start it.
- [ ] The installed `Enigma.WorkTracker.Desktop.exe` shows `X.Y.Z` as its product version
      (*Properties › Details*).
- [ ] The existing data opens: the projects, topics, tasks and follow-ups are all there.
- [ ] `git tag` lists `X.Y.Z` on the merge commit on `main`, and the tag is on the remote (once there
      is one).

## The Windows installer's identity

There is no committed MSI profile per version. `buildmsi.ps1` writes the profile on every build from
`Directory.Build.props` (the version) and its own constants, so a release changes nothing for the
installer.

- **`upgradeCode`** is `9978568e-0f50-45da-956a-7cca6e4564be`, written once in `buildmsi.ps1` for
  1.0.0. It must never change: an MSI with another code installs beside the old version instead of
  replacing it.
- **`productId`** is new for every build.
