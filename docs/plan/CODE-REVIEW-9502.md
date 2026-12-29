# CODE-REVIEW-9502 — [High] Secrets readable off Windows

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-9502-owner-only-files`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SEC-02`, severity High, of `docs/review/2026-12-29-solution.md`.

## Objective

Off Windows, only the user's own account can read the settings file, the MCP configuration file and
the application's folder.

## Finding

**Off Windows, the API key and the database password sit in clear text in files other local accounts may read**

**Locations**
- `src/Enigma.WorkTracker.Core/Settings/SecretProtectors.cs:75-83`
- `src/Enigma.WorkTracker.Core/ServiceCollectionExtensions.cs:32-35`
- `src/Enigma.WorkTracker.Core/Settings/JsonAppSettingsStore.cs:97`
- `src/Enigma.WorkTracker.Assistant/Mcp/WorkTrackerMcpServer.cs:112`
- `src/Enigma.WorkTracker.Core/AppPaths.cs:77-81`

**Why it matters** — on Linux and macOS `PlainSecretProtector` writes `plain:` followed by the secret into `settings.json`. That file, the `mcp-config.json` holding the bearer token of the running MCP server, and their directories are created with the default mode (0644 and 0755 under the usual umask). On a shared machine another account can read the Anthropic API key and the connection string, or call the assistant's tools while the app runs. The UI warns that the value is not encrypted (`Views/Settings/AssistantSignInSettingsView.axaml:43-45`) but not about who can read it.

**Recommended fix** — create the root directory with `UnixFileMode.UserRead | UserWrite | UserExecute` and the two files with `UserRead | UserWrite` (`FileStreamOptions.UnixCreateMode`), tightening existing ones at startup; as a second step, an `ISecretProtector` over the OS keyring (libsecret, Keychain) so the key leaves the settings file.

**Rule** — review-standards `reference/security.md` §Data at rest and in the UI, §Paths and files.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- On Windows the files inherit the profile's access list and the secrets are DPAPI-encrypted:
  nothing changes there.
- `AppPaths.EnsureCreated` creates the folders; `JsonAppSettingsStore.SaveAsync` writes a `.tmp`
  file and moves it over, so the mode of the temporary file is the mode of the result.
- `ENIGMA_WORKTRACKER_HOME` can point the home at a folder the user made and may share.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. Core: one internal helper that gives the `FileStreamOptions` / directory mode of an owner-only
   file or folder (`UserRead | UserWrite`, plus `UserExecute` for a folder) and is a no-op on
   Windows.
2. `AppPaths.EnsureCreated` creates missing folders with mode 0700, tightens an existing default
   home and its sub-folders, and leaves an existing overridden root as it is.
3. `JsonAppSettingsStore` writes its temporary file with mode 0600, and `Load` tightens an existing
   `settings.json`; a refusal to change the mode is logged as a warning and never stops the start.
4. `WorkTrackerMcpServer` writes `mcp-config.json` with mode 0600 from the first byte (an older file
   is deleted first).
5. README: say what protects the secrets on each system.
6. Tests with `Assert.SkipWhen(OperatingSystem.IsWindows(), …)`: new files and folders, tightening,
   the overridden root.

## Acceptance criteria

- On Linux: root and sub-folders 0700, `settings.json` and `mcp-config.json` 0600, on a new home and
  on an existing 0755/0644 one.
- An existing folder named by `ENIGMA_WORKTRACKER_HOME` keeps its mode; the two secret files in it
  are 0600.
- The Windows code path does not change.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- An `ISecretProtector` over the OS keyring (libsecret, Keychain), the review's "second step": see
  the decisions.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Build the keyring protector too? | No, recorded as a follow-up | Owner-only files close the finding (other accounts can no longer read the secrets); a keyring adds a system dependency, changes where the key lives, and could be tried on neither macOS nor without writing to the user's real keyring | libsecret through P/Invoke; the `secret-tool` program |
| Tighten an overridden root? | No | The user may have chosen, and shared, that folder; the files that hold secrets are tightened anyway | Tighten everything |
