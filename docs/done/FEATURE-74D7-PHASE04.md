# FEATURE-74D7-PHASE04 — Panel texts, refused key, README

## Summary

The last visible pieces of the sign-in. A key Anthropic refuses is now reported with a message that
names Settings instead of Claude Code's "Fix external API key". The assistant panel's status line and
limit notices name the account in use: the API key or the Claude subscription. The README describes
both sign-ins, where the key is kept and how it reaches Claude Code, and the installer's note no
longer asks for a signed-in Claude Code.

## Files/modules touched

- Modified: `src/Enigma.WorkTracker.Assistant/AssistantEvent.cs`,
  `src/Enigma.WorkTracker.Assistant/Cli/ClaudeStreamParser.cs`,
  `src/Enigma.WorkTracker.Assistant/ClaudeCliAssistantClient.cs`,
  `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs`
- Tests modified: `tests/Enigma.WorkTracker.Assistant.UnitTests/Cli/ClaudeStreamParserTests.cs`,
  `ClaudeCliAssistantClientTests.cs`, `Fixtures.cs`, `LiveClaudeCliTests.cs`
- Modified: `README.md`, `packaging/linux/install.sh`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-74D7.md`

## Deviations & follow-ups

- A refused key is also written to the log as a warning ("Anthropic refused the saved API key for
  this turn (HTTP 401)."), without the key. Not in the plan.
- When the sign-in is changed during a conversation, the panel drops the model and the limit of the
  last answer and shows the account of the next message again. The plan only described the state
  before the first message.
- The README also says: what "Unlimited" file access can read (`settings.json`, the key), that the
  model sets the price of a message under an API key, and that the key is not checked when saved.
- The README's what's-new line still names 2.0: it belongs to `FEATURE-6294`.
- **Still not verified:** a turn that succeeds with a real API key (no key on the build machine).
  Run `WORKTRACKER_TEST_CLAUDE_API_KEY=<key> dotnet test --project
  tests/Enigma.WorkTracker.Assistant.UnitTests --filter-method "*ARealTurn_WithAnApiKey*"`.
- **Not seen:** the "`<model>` · API key" status and the two API-key limit notices need an answered
  turn under a key. Whether Claude Code sends limit events under a key at all is unknown; the
  notices are there in case it does.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-74D7-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors, no `AVLN` line.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 917 total, 835 passed, 80 skipped, 2 failed, the
  baseline's two.
- Tests added (11): the parser reads `api_error_status` (1) and gives none for a missing, null,
  text or fractional value (4); the client replaces the text of a 401 under a key and logs it (1),
  leaves a 401 under the subscription (1) and any other result under a key (4: 429, 500, an error
  without a status, a 401 that is not an error).
- Live, on the build machine (`WORKTRACKER_TEST_CLAUDE=1`, one test,
  `ARealTurn_WithARefusedKey_UsesTheKey_NotTheStoredLogin`): passed. The real Claude Code 2.1.358
  used the key (`apiKeySource` = `ANTHROPIC_API_KEY`), Anthropic answered 401, and the turn ended
  with the new message and no `TurnFailed`. Nothing was billed.
- Panel status, read from the view model over the application's own services and a temporary home:
  fresh home → "Add your Anthropic API key in Settings to use the assistant."; key saved → "Uses
  your Anthropic API key."; subscription chosen → "Uses your Claude subscription."; key removed →
  the first text again.
- `git grep -n -i "subscription" -- README.md src packaging`: every hit names the subscription as
  one of two sign-ins, or is code of the subscription path.
- `bash -n packaging/linux/install.sh`: no syntax error.

## Documentation sweep

- `README.md`: the edits are this phase's step 4 (opening paragraph, *Requirements*, the
  `settings.json` row of *Where your data lives*, *Assistant* › How it works, Sign-in, File access
  and Model, *Tests that need something external*).
- Nothing else edited: `docs/RELEASE.md` does not speak of the assistant's sign-in, and
  `RELEASENOTES.md` gets its 2.1.0 section in `FEATURE-6294`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where is the refused key's text replaced? | In the client, on the `result` line | It knows the sign-in; the panel shows the result text when nothing was streamed |
| Which results are replaced? | An error with status 401 under the API-key sign-in only | Any other failure keeps Claude Code's own words |
| Which account does the status show after an answer? | The one Claude Code reported (`apiKeySource`) | It is what was really billed |
| The sign-in changes mid-conversation? | The status goes back to the account of the next message | A 5-hour limit shown under an API key would be wrong |
| The upgrade rule in the README? | One paragraph under Sign-in | It is the one surprise an update can bring |
