# FEATURE-74D7-PHASE01 — Sign-in setting and API key store

## Summary

The settings can now say which account the assistant uses, and hold an API key. `AssistantSettings`
gains `Authentication` (`ApiKey` on a first use) and `ApiKey` (protected form). A `settings.json`
that has no `assistant.authentication` value, which is every file written up to 2.0.0, reads as
`Subscription`. `AssistantSignInService` is the one place that reads, protects, saves and removes the
key and switches the sign-in. Nothing starts Claude Code differently yet: that is PHASE02.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Settings/AssistantAuthentication.cs`,
  `src/Enigma.WorkTracker.Assistant/AssistantSignIn.cs`,
  `tests/Enigma.WorkTracker.Assistant.UnitTests/AssistantSignInServiceTests.cs`
- Modified: `src/Enigma.WorkTracker.Core/Settings/AssistantSettings.cs`,
  `src/Enigma.WorkTracker.Core/Settings/JsonAppSettingsStore.cs`,
  `src/Enigma.WorkTracker.Assistant/ServiceCollectionExtensions.cs`,
  `tests/Enigma.WorkTracker.Core.UnitTests/Settings/JsonAppSettingsStoreTests.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-74D7.md`

## Deviations & follow-ups

- A refused key throws `DomainValidationException`, not the `ArgumentException` the plan names: it is
  the type the Desktop already shows to the user, and its message carries no "(Parameter …)" suffix.
- Two existing expectations in `JsonAppSettingsStoreTests` changed with the upgrade rule
  (`Load_NullSections_FallBackToTheirDefaults`, `Load_ANullModel_FallsBackToTheDefaultModel`): a file
  without the value now gives `Subscription`.
- No registration test exists in `Assistant.UnitTests`, so none was added (the plan's condition).
- **Pre-existing, left alone:** two tests fail on Linux, the build machine of this run, and passed on
  Windows in the earlier runs: `ClaudeCliLocatorTests.Path_IsSearchedInOrder` and
  `ClaudeCliLocatorTests.ConfiguredPath_ThatDoesNotExist_FallsBackToPath`. They build Windows paths
  with `Path.Combine`, which joins with `/` here. Follow-up: make the two tests independent of the
  platform's separator.
- The roadmap diff is large because the table was re-padded for the wider `IN PROGRESS` status.

## Build/test evidence

- **Baseline of the run**, on `feature/2026-12-29-assistant-api-key` at `59e8a1e` (the starting
  `HEAD` `852e9af` plus the plan), Linux, .NET SDK 10.0.103:
  - `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
  - `dotnet test --solution Enigma.WorkTracker.slnx`: 837 total, 757 passed, 78 skipped, 2 failed
    (the two `ClaudeCliLocatorTests` above).
- After this phase: `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
  `dotnet test --solution Enigma.WorkTracker.slnx`: 866 total, 786 passed, 78 skipped, 2 failed, the
  same two.
- Tests added: 9 cases in `JsonAppSettingsStoreTests` (first use, round trip of both sign-ins and
  the protected key, a 2.0.0 file, four files without the value, a file that says `ApiKey`) and 20
  in `AssistantSignInServiceTests` (default, save and read back, trim, five refusals, the length
  limit, no value repeated in a refusal, a hand-typed key, an unreadable key, an empty protected key,
  remove, the subscription, no needless save, encryption flag, an encrypting protector, `ToString`).

## Documentation sweep

- Nothing edited. No document describes the settings file's assistant values, and the application
  does not act on the new ones yet; the README changes with PHASE04, as planned.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Which exception refuses a key? | `DomainValidationException` | Already caught and shown by the Desktop; exact message |
| A file holding the JSON literal `null`? | `Subscription` | The rule is "a file without the value", whatever else it lacks |
| A file renamed as invalid JSON? | The defaults, so `ApiKey` | Unchanged behaviour: an unreadable file is a reset |
| A protected key that is empty (`plain:`)? | Counts as no key | An empty variable would be worse than a clear message |
| How is "no save when nothing changes" told? | The store's `Changed` event in the test | The fake store raises it on every save |
