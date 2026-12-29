# CODE-REVIEW-9502 — [High] Secrets readable off Windows

## Summary

Outside Windows the application's folders are now created with mode 0700, and the two files that hold
secrets, `settings.json` and the assistant's `mcp-config.json`, with 0600 from their first byte. A home
folder and a settings file left by an earlier version are closed at the next start. On Windows nothing
changes: the profile already restricts the files, and the secrets are encrypted.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/OwnerOnly.cs`
- Modified: `src/Enigma.WorkTracker.Core/AppPaths.cs`,
  `src/Enigma.WorkTracker.Core/Settings/JsonAppSettingsStore.cs`,
  `src/Enigma.WorkTracker.Assistant/Mcp/WorkTrackerMcpServer.cs`,
  `src/Enigma.WorkTracker.Assistant/Tools/HtmlToPdfConverter.cs` (`ConfigureAwait` on the page server)
- Modified: `AppPathsTests.cs`, `JsonAppSettingsStoreTests.cs`, `WorkTrackerMcpServerTests.cs`
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/CODE-REVIEW-9502.md`

## Deviations & follow-ups

- **The secrets are still plain text off Windows**, now in a file only the account can open. A protector
  over the OS keyring (libsecret, Keychain) stays open: see the plan's decisions.
- A folder that cannot be closed at the start is not logged: the log is in one of those folders and is
  not open yet. The settings file is, as a warning.
- `OwnerOnly` is public, not internal as planned: the Assistant project needs it too.
- Six older `await using` statements in Core have no `ConfigureAwait(false)`; those in the storage and
  exchange code are looked at when `CODE-REVIEW-0297` and `CODE-REVIEW-2587` edit them.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 946 total, 863 passed, 81 skipped, the baseline's 2
  failed. 7 tests added; they are skipped on Windows, which has no file modes.
- One fix cycle: `Start_CompletesWhileTheCallersContextIsBlocked` failed because the new `await using`
  captured the caller's context.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Reuse an existing temporary or configuration file? | Delete it, then create | The mode counts only at creation | Setting the mode after opening (readable for a moment) |
| Sub-folders of a root the user chose | New ones 0700, existing ones kept | The same rule as for the root | Closing them |
