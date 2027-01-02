# FEATURE-2B65 — Release 2.4.0

## Summary

2.4.0 is prepared: the version is set, and the release notes and the README's what's-new line describe the new window
(`FEATURE-DDAB`) and the text fields (`FEATURE-82CB`). The runbook's pre-flight ran in Release on Linux, and the
published build started on an empty home and on one written by 2.3.0. Nothing was tagged, merged into `develop` or
`main`, or pushed: those commands are at the end of this file.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-2B65.md`

## Dependencies

Enigma.Avalonia.Desktop 1.4.0 → 1.6.0, see `FEATURE-DDAB-PHASE01.md`. In all 8 projects, `dotnet list package
--outdated`: no update left; `--vulnerable --include-transitive`: none.

## Deviations & follow-ups

- **To do before the tag: start it on Windows**, the main platform. The new window was run on Linux only, by this build
  and by the library's authors. Look at dragging and double-clicking the title bar, the snap layouts, the three window
  buttons, a maximized window, and each choice of Settings › Shell. The release notes say that this was not done; take
  the sentence out once it is.
- Nobody has looked at the real window either: it was started, and its views were looked at in off-screen renders, which
  show neither the rounded corners nor the shadow.
- **On Linux, the application does not close on a terminate signal** (`kill`, or a system shutting down): it stops its
  services and the window stays. 2.3.0 does the same. Worth an item of its own.
- Still open since 2.2.0: printing a PDF with a real browser. No database server, Claude Code or SQL Server test was run;
  this release changes nothing there.
- The Release build carries `2.4.0+5b1b1ca…`, the commit before this one. A build made after the merge carries the merge
  commit.

## Build/test evidence

- Baseline: see `FEATURE-DDAB-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx -c Release --no-incremental`: 0 warnings, 0 errors.
- Release suite, its projects run side by side and the Desktop's in parts: 1363 total, 1255 passed, 108 skipped, 0
  failed. The skips are the baseline's.
- `packaging/linux/publish.sh`, in a copy of the source: exit 0; 74 MB; it reports 2.4.0.
- Empty home (`ENIGMA_WORKTRACKER_HOME`): running after 9 s, nothing on stdout or stderr, no `[ERR]`, `[FTL]` or `[WRN]`
  line from the start. One `[WRN]` of the web server followed two minutes later, in the process that the terminate signal
  above had left half stopped.
- Home written by the code of 2.3.0 (settings, a project, a topic, a task, a follow-up): the same, without that warning.
  The log shows its setting for file access, and the data files are the same byte for byte.
- A `settings.json` with a `shell` part, opened and saved by the code of 2.3.0: read without an error, and the part is
  gone, as the notes say.
- `RELEASENOTES.md`: only additions, on top.

## Documentation sweep

- `README.md`: the what's-new line names 2.4 (this item's step). Nothing else was stale.

## Commands left to the user

Nothing below was run. From the repository root:

```powershell
# 0. Before tagging, on Windows: publish, then start it and look at the window.
powershell -ExecutionPolicy Bypass -File packaging\windows\publish.ps1
src\Enigma.WorkTracker.Desktop\bin\Release\net10.0\win-x64\publish\Enigma.WorkTracker.Desktop.exe
```

```bash
# 1. Review the run.
git log --first-parent develop..feature/2027-01-02-shell-window-editors
git diff develop...feature/2027-01-02-shell-window-editors

# 2. Merge into develop, then into main (docs/RELEASE.md, step 2).
git switch develop
git merge --no-ff feature/2027-01-02-shell-window-editors
git switch main
git merge --no-ff develop

# 3. Tag: bare X.Y.Z, as `git tag` shows for the earlier releases.
git tag 2.4.0

# 4. Push.
git push origin develop main
git push origin 2.4.0

# 5. Install on Linux (publishes, then installs under $HOME).
packaging/linux/install.sh
```

```powershell
# The Windows installer (needs: dotnet tool install --global wix). It runs git clean -dxf first.
powershell -ExecutionPolicy Bypass -File packaging\windows\buildmsi.ps1
```

Then the runbook's step 7: the launcher entry starts the application, About shows 2.4.0, and the existing data opens.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The window was not run on Windows: hold the release back? | Prepare it, say so in the notes, and make it the first command | The tag is the user's | Quarantine; saying nothing |
| Tell how to get the former navigation bar back? | Yes, with the name of the setting | The default look changes for everyone who updates | Only describing the new one |
