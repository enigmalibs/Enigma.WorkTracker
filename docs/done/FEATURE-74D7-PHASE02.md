# FEATURE-74D7-PHASE02 — Claude Code started with the sign-in

## Summary

Claude Code is now started the way Settings say. One class, `ClaudeCliLauncher`, starts every Claude
Code process: in the assistant's folder, with the six account variables taken out of the inherited
environment and, for the API-key sign-in, the saved key set as `ANTHROPIC_API_KEY`. A turn and the
status check both go through it. A turn that should use a key and has none fails with a message and
starts no process, so Claude Code cannot fall back to its stored subscription login. The status check
knows which sign-in it was made for and says whether the assistant is ready for it.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Assistant/Cli/ClaudeCliEnvironment.cs`,
  `src/Enigma.WorkTracker.Assistant/Cli/ClaudeCliLauncher.cs`
- Modified: `src/Enigma.WorkTracker.Assistant/ClaudeCliAssistantClient.cs`,
  `src/Enigma.WorkTracker.Assistant/Cli/ClaudeCliStatus.cs`,
  `src/Enigma.WorkTracker.Assistant/Cli/ClaudeCliArguments.cs`,
  `src/Enigma.WorkTracker.Assistant/Cli/ProcessRunner.cs`,
  `src/Enigma.WorkTracker.Assistant/AssistantEvent.cs` (a comment),
  `src/Enigma.WorkTracker.Assistant/ServiceCollectionExtensions.cs`
- Tests created: `Cli/ClaudeCliEnvironmentTests.cs`, `Cli/ClaudeCliLauncherTests.cs`,
  `Cli/SystemProcessRunnerTests.cs`, `Fakes/StubSignInService.cs`, `Fakes/StubClaudeCliLocator.cs`
  (all under `tests/Enigma.WorkTracker.Assistant.UnitTests/`)
- Tests modified: `ClaudeCliAssistantClientTests.cs`, `Cli/ClaudeCliStatusServiceTests.cs`,
  `Cli/ClaudeCliArgumentsTests.cs`, `Fixtures.cs`, `LiveClaudeCliTests.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-74D7.md`

## Deviations & follow-ups

- `ClaudeCliStatus` takes `Authentication` and `SignInProblem` as positional parameters, not as
  properties with defaults: a default would have made every status "API key" unless told otherwise.
- The status check starts its commands **without** the key, in both sign-ins: `--version` does not
  sign in, and `auth status` runs for the subscription only. Not in the plan; it keeps the key out of
  two processes that have no use for it.
- A live test was added beyond the plan, `ARealTurn_WithARefusedKey_UsesTheKey_NotTheStoredLogin`
  (with `WORKTRACKER_TEST_CLAUDE=1`): a value Anthropic refuses, so nothing is billed, and the `init`
  line still shows `ANTHROPIC_API_KEY` as the key source. It was run once on the build machine, where
  a subscription login is stored: **passed** (Claude Code 2.1.358).
- **Not verified:** a turn that succeeds with a real key. `ARealTurn_WithAnApiKey_IsBilledToTheKey`
  does it when `WORKTRACKER_TEST_CLAUDE_API_KEY` holds a key; the build machine has none.
- **Not verified against the live CLI:** that the new `Read(<home>/settings.json*)` rule stops the
  `Read`, `Grep` and `Glob` tools in "App folder" access. Checking it needs a turn billed to the
  subscription or to a key; the argument is unit-tested. Follow-up: one live test, in the shape of
  `AppDirectoryAccess_WritesInTheFilesFolder_ButNotInTheDataFolder`.
- With "Unlimited" file access the assistant can read `settings.json`, and its shell sees
  `ANTHROPIC_API_KEY`: that level has no permission check by design. PHASE04 says so in the README.
- Until PHASE03 the Settings page has no place to enter a key, and its Assistant card still calls
  only a `claude.ai` login "ready": the application is whole again after PHASE03.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-74D7-PHASE01.md` (0 warnings; 2 failing tests, both in
  `ClaudeCliLocatorTests`, on Linux).
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 906 total, 824 passed, 80 skipped, 2 failed, the
  baseline's two.
- `git grep -n RemovedEnvironmentVariables -- src`: `Cli/ProcessRunner.cs` only.
- Tests added (40): the environment rules (5), the launcher (8), real child processes through
  `SystemProcessRunner` (4: inherited, removed, set, removed then set), the client (6: the key in the
  environment and nowhere else, no key means no process, a missing CLI is said first, the warning on
  each mismatch and none when they agree), the status check (12: both sign-ins, `IsReady`), the
  arguments (3: the `Read` rule, absent at the other levels), the live tests (2, skipped by default).

## Documentation sweep

- Nothing edited. The README does not describe the environment of the Claude Code process, and what
  it says of "App folder" access is still true; its sign-in and file-access paragraphs change in
  PHASE04, as planned.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| `Authentication` and `SignInProblem` on the status: parameters or defaulted properties? | Positional parameters | No silent default for the account a status describes |
| Pass the key to `--version` and `auth status`? | No | They do not need it |
| A missing CLI and a missing key at once: which message? | The missing CLI | It is the first thing to fix, and the Settings card shows the other |
| Where is the mismatch warning decided? | In the client, from the `init` line | It is the only proof of what the process really used |
| How to prove the key reaches a real process without a key? | A live test with a refused key | The key source is reported before Anthropic answers, and a refusal costs nothing |
| Where do the stub locator and sign-in live? | `Fakes/`, shared | Three test classes need them; the private copies were removed |
