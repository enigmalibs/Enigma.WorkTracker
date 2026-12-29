# FEATURE-74D7 — Assistant: API key or subscription

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-74d7-phase01-sign-in-setting`, `feature/feature-74d7-phase02-launch-with-sign-in`, `feature/feature-74d7-phase03-sign-in-card`, `feature/feature-74d7-phase04-panel-and-readme`
**Run:** feature/2026-12-29-assistant-api-key

## Objective

The assistant can be paid for in two ways, chosen in Settings: an **Anthropic API key** or the
**Claude subscription** Claude Code is signed in with. The first time the application is used it is
set to the API key; the user switches to the subscription if they want it.

## Context & constraints

- **The draft's claim is true.** Until now the assistant only works with the subscription:
  - `ClaudeCliAssistantClient.RemovedEnvironmentVariables` takes `ANTHROPIC_API_KEY`,
    `ANTHROPIC_AUTH_TOKEN`, `ANTHROPIC_BASE_URL` and the three `CLAUDE_CODE_USE_*` variables out of
    the Claude Code process, so nothing but the stored subscription login can be used;
  - `AssistantSettingsViewModel.Show` is ready only when `authMethod` is `claude.ai`, and calls any
    other login a problem (`OtherLoginText`);
  - no setting holds a key.
- **Claude Code stays the engine** in both modes: it runs the turn, reaches the in-process MCP server
  and applies the file-access levels. Only the account changes.
- Verified with Claude Code 2.1.358 on the build machine (Linux), a subscription login being stored:
  - `ANTHROPIC_API_KEY=… claude auth status` answers `"authMethod": "api_key"`,
    `"apiKeySource": "ANTHROPIC_API_KEY"`, `"loggedIn": true`, without checking the key;
  - a headless turn (`-p --output-format stream-json`) with the variable set starts with
    `"apiKeySource":"ANTHROPIC_API_KEY"` in its `init` line: the variable wins over the stored login;
  - with an invalid key the turn ends with
    `{"type":"result","subtype":"success","is_error":true,"result":"Invalid API key · Fix external API key","api_error_status":401,…}`
    and exit code 1.
  - **Not verified:** a successful turn with a real key (the build machine has none). PHASE02 adds an
    opt-in live test for it.
- Secrets already have a home: `ISecretProtector` (`dpapi:` on Windows, `plain:` elsewhere), used for
  the storage connection string through `WorkTrackerStoreFactory`.
- House limits met by the existing code: at most four constructor dependencies, logger included
  (`ClaudeCliAssistantClient`, `AssistantConversation`, `AssistantSettingsViewModel` and
  `AssistantPanelViewModel` are all at four). No MVVM source generators; explicit usings.
- The Desktop project has no test project. Logic that can be tested lives in Core and Assistant.
- `JsonAppSettingsStore` writes the whole settings record at each save; `settings.json` does not exist
  until a setting is changed.

## Decisions

- **Two sign-ins**, `AssistantAuthentication.ApiKey` and `AssistantAuthentication.Subscription`, saved
  as `assistant.authentication` in `settings.json`. The key is saved beside it as `assistant.apiKey`,
  in protected form.
- **First use is the API key.** `new AssistantSettings()` has `Authentication = ApiKey`. A
  `settings.json` that exists and has no `assistant.authentication` value was written by an earlier
  version, whose only sign-in was the subscription: it reads as `Subscription`.
- **The key reaches Claude Code through its environment only**: `ANTHROPIC_API_KEY`, set on the child
  process. Never a command-line argument, never logged, never sent back to a view.
- **Only a key entered in Settings is used.** An `ANTHROPIC_API_KEY` in the application's own
  environment is still removed in both modes.
- **The other five variables are always removed**: a saved key goes to Anthropic's API, not to a base
  URL, a token or a cloud provider found in the environment.
- **No key, no turn.** With `ApiKey` chosen and no readable key, a turn fails with a message and no
  process starts (it would otherwise fall back to the stored subscription login).
- **One place starts Claude Code**: `ClaudeCliLauncher` (locator, process runner, paths, sign-in). The
  client and the status check go through it, which also keeps them within four dependencies.
- **The Settings page gets its own card**, "Assistant sign-in", between "Assistant" and "Assistant
  file access".

## PHASE01 — Sign-in setting and API key store

**Status:** DONE
**Branch:** `feature/feature-74d7-phase01-sign-in-setting`

### Steps

1. `src/Enigma.WorkTracker.Core/Settings/AssistantAuthentication.cs`: `public enum
   AssistantAuthentication { ApiKey, Subscription }`, each value documented (an Anthropic API key,
   billed per use to the API account; the Claude subscription Claude Code is signed in with).
2. `Core/Settings/AssistantSettings.cs`:
   - `public AssistantAuthentication Authentication { get; init; } = AssistantAuthentication.ApiKey;`
   - `public string? ApiKey { get; init; }`: the key in protected form (see `ISecretProtector`);
     unused by `Subscription`.
   - The class summary no longer says only "How the assistant reaches Claude Code".
3. `Core/Settings/JsonAppSettingsStore.cs`, `Load`: when the file exists, read whether
   `assistant.authentication` is present (a `JsonNode` over the same text; exact camel-case names,
   as the serializer matches them). Absent, or `assistant` null or missing: `Authentication =
   Subscription`. `Normalize` takes that flag. A missing file still gives `new AppSettings()`.
4. `src/Enigma.WorkTracker.Assistant/AssistantSignIn.cs`:
   - `public sealed record AssistantSignIn(AssistantAuthentication Authentication, string? ApiKey,
     string? Problem)`: how the next Claude Code process signs in. `ApiKey` is the key in clear, only
     when `Authentication` is `ApiKey` and a key is saved and readable. `Problem` says, for the user,
     why a turn cannot start; `null` when it can. `ToString` is overridden and never prints the key.
   - `public interface IAssistantSignInService`: the Settings page's only entry point to the sign-in.
     - `AssistantAuthentication Authentication { get; }`: the saved choice.
     - `bool HasApiKey { get; }`: a key is saved, readable or not.
     - `bool KeyIsEncrypted { get; }`: `ISecretProtector.IsEncrypted`.
     - `AssistantSignIn GetCurrent()`.
     - `Task UseAsync(AssistantAuthentication authentication, CancellationToken cancellationToken = default)`.
     - `Task SaveApiKeyAsync(string apiKey, CancellationToken cancellationToken = default)`.
     - `Task RemoveApiKeyAsync(CancellationToken cancellationToken = default)`.
   - `public sealed class AssistantSignInService(IAppSettingsStore, ISecretProtector)`:
     - `GetCurrent`: `Subscription` → `(Subscription, null, null)`. `ApiKey` with no saved value →
       `Problem = NoApiKeyMessage`. A saved value is unprotected when it carries a known prefix
       (`SecretFormat.IsProtected`), else taken as typed by hand; a `StorageException` →
       `Problem = UnreadableApiKeyMessage`.
     - `SaveApiKeyAsync`: trims; an `ArgumentException` whose message can be shown when the key is
       empty, longer than 512 characters, or holds a white-space or control character; else saves
       `Protect(key)`.
     - `RemoveApiKeyAsync` saves `ApiKey = null`; `UseAsync` saves the choice. Each is a no-op when
       nothing changes. Every save starts from `settings.Current` at that moment.
     - `NoApiKeyMessage`: "No API key is saved. Enter your Anthropic API key in Settings > Assistant
       sign-in, or choose your Claude subscription there."
     - `UnreadableApiKeyMessage`: "The saved API key cannot be read on this system. Enter it again in
       Settings > Assistant sign-in."
5. `Assistant/ServiceCollectionExtensions.cs`: `AddSingleton<IAssistantSignInService, AssistantSignInService>()`.
6. Tests:
   - `Core.UnitTests/Settings/JsonAppSettingsStoreTests.cs`: no file → `ApiKey`; a file written by
     the store round-trips `ApiKey` and `Subscription` and the protected key; a 2.0.0 file (an
     `assistant` section with `claudeExecutablePath`, `model`, `fileAccess` only) → `Subscription`,
     the other values kept; `"assistant": null` → `Subscription`; no `assistant` property →
     `Subscription`.
   - `Assistant.UnitTests/AssistantSignInServiceTests.cs`, with `FakeAppSettingsStore` and
     `PlainSecretProtector`: the default is `ApiKey` with `NoApiKeyMessage`; save then `GetCurrent`
     gives the key, and the settings hold `plain:<key>`; surrounding white space is trimmed; empty,
     inner space, line break and 513 characters are refused and nothing is saved; a value without a
     prefix is used as it is; a `dpapi:` value under the plain protector gives
     `UnreadableApiKeyMessage`; remove clears it; `UseAsync(Subscription)` gives no key and no
     problem while keeping the saved key; `HasApiKey` and `KeyIsEncrypted`; `ToString` of a sign-in
     holding a key does not contain it; no save when nothing changes.
   - `Assistant.UnitTests` DI: if a registration test exists there, it resolves
     `IAssistantSignInService`; otherwise none is added.

### Acceptance criteria

- A fresh home gives `Authentication == ApiKey`; a `settings.json` without the value gives
  `Subscription`; a saved choice is kept.
- The key is never stored in clear by the service on Windows (`dpapi:`), and is stored `plain:`
  elsewhere; `AssistantSignIn.ToString()` never shows it.
- The running application behaves as before: nothing reads the new setting yet.
- `dotnet build`: 0 warnings / 0 errors. `dotnet test`: no failure the baseline did not have.

## PHASE02 — Claude Code started with the sign-in

**Status:** DONE
**Branch:** `feature/feature-74d7-phase02-launch-with-sign-in`

### Steps

1. `Assistant/Cli/ProcessRunner.cs`: `ProcessSpec` gains `public IReadOnlyDictionary<string, string>
   EnvironmentVariables { get; init; }`, empty by default: variables set in the child's environment
   after the removals. `SystemProcessRunner.Start` applies them after removing. The positional
   parameters do not change (`HeadlessBrowserPdfConverter` is untouched).
2. `Assistant/Cli/ClaudeCliEnvironment.cs`, `public static class`:
   - `ApiKeyVariable = "ANTHROPIC_API_KEY"`;
   - `RemovedVariables`: the six names, moved from `ClaudeCliAssistantClient`;
   - `SetVariables(AssistantSignIn signIn)`: `{ ANTHROPIC_API_KEY = key }` when the sign-in is
     `ApiKey` with a key, else empty.
3. `Assistant/Cli/ClaudeCliLauncher.cs`:
   - `public sealed record ClaudeCliTarget(string? Executable, AssistantSignIn SignIn)`: the Claude
     Code to start now; `Executable` is `null` when none is found.
   - `public interface IClaudeCliLauncher { ClaudeCliTarget Resolve(); IRunningProcess
     Start(ClaudeCliTarget target, IReadOnlyList<string> arguments, string? standardInput); }`
   - `ClaudeCliLauncher(IClaudeCliLocator, IProcessRunner, IAppPaths, IAssistantSignInService)`:
     `Resolve` reads the executable and `GetCurrent()`; `Start` creates the assistant directory and
     starts the executable there with `RemovedVariables` and `SetVariables(target.SignIn)`. It
     throws `InvalidOperationException` for a target without an executable.
4. `Assistant/ClaudeCliAssistantClient.cs`: constructor `(IClaudeCliLauncher, IAppPaths,
   ILogger<ClaudeCliAssistantClient>)` and the internal one with the timeout.
   - No executable → `NotFoundMessage`, as today. `target.SignIn.Problem` → `TurnFailed(problem)`,
     no process.
   - The process is started through the launcher.
   - The `init` line's `apiKeySource` is compared with the sign-in: a warning is logged when the
     subscription was chosen and the source is not `none`, or the API key was chosen and it is `none`
     (the message names the chosen sign-in and the source, never a key).
   - "Assistant turn starting" also logs the sign-in (`ApiKey` or `Subscription`).
   - Summaries no longer say "signed in with the user's Claude subscription".
5. `Assistant/Cli/ClaudeCliStatus.cs`:
   - `ClaudeCliStatus` gains `AssistantAuthentication Authentication` (the sign-in the check was made
     for) and `string? SignInProblem`, and a computed `bool IsReady`: installed, signed in, and
     `AuthMethod` is `claude.ai` for `Subscription` or `api_key` for `ApiKey`.
   - `ClaudeCliStatusService(IClaudeCliLauncher)` and the internal one with the timeout.
   - `Subscription`: `--version` then `auth status`, as today.
   - `ApiKey`: `--version` only. With a usable key: `IsLoggedIn = true`, `AuthMethod = "api_key"`.
     Without: `IsLoggedIn = false`, `SignInProblem` = the sign-in's problem. `auth status` is not
     run: it does not check a key.
6. `Assistant/Cli/ClaudeCliArguments.cs`: in `AppDirectory` access, `Read` of `settings.json*` in the
   home folder is denied too (one more `--disallowedTools` rule, `Read(<root>/settings.json*)`): the
   file now holds a key that is plain text outside Windows. `--bare` is still never passed: the
   subscription sign-in needs the login it disables.
7. `Assistant/ServiceCollectionExtensions.cs`: `AddSingleton<IClaudeCliLauncher, ClaudeCliLauncher>()`.
8. Tests (`Assistant.UnitTests`):
   - `Cli/ClaudeCliEnvironmentTests.cs`: the six names; the key is set only for `ApiKey` with a key.
   - `Cli/ClaudeCliLauncherTests.cs`: `Resolve` gives the located executable and the sign-in; `Start`
     uses the assistant directory (created), the removed names, the key for `ApiKey`, nothing set for
     `Subscription`; no executable throws.
   - `Cli/SystemProcessRunnerTests.cs`: a real child (`cmd /c echo` on Windows, `/bin/sh -c` elsewhere)
     sees a set variable, and does not see a removed one that the test process holds.
   - `ClaudeCliAssistantClientTests.cs`: built through a launcher over the same fakes, signed in with
     the subscription by default, so the existing tests keep their meaning. New: `ApiKey` puts the key
     in the spec's environment and nowhere in its arguments or input; `ApiKey` without a key fails
     with `NoApiKeyMessage` and starts nothing; a warning is logged on each mismatch and none when
     they agree.
   - `Cli/ClaudeCliStatusServiceTests.cs`: the existing cases under `Subscription` (their expected
     records gain the two members); `ApiKey` with a key → ready, one process (`--version`);
     `ApiKey` without → not signed in, `SignInProblem` set; `IsReady` for a subscription login under
     `ApiKey` is not reachable (no `auth status`), so it is tested on the record directly.
   - `Cli/ClaudeCliArgumentsTests.cs`: the new `Read` rule in `AppDirectory`; absent otherwise.
   - `LiveClaudeCliTests.cs`: the three tests set `Authentication = Subscription`. A fourth,
     `ARealTurn_WithAnApiKey`, runs when `WORKTRACKER_TEST_CLAUDE_API_KEY` holds a key: one `haiku`
     turn, `apiKeySource` is `ANTHROPIC_API_KEY`, no `TurnFailed`.

### Acceptance criteria

- With `Subscription`, the started process has no `ANTHROPIC_API_KEY`; with `ApiKey` and a saved key
  it has exactly that key; the other five variables are removed in both.
- With `ApiKey` and no key, `RunTurnAsync` yields one `TurnFailed(NoApiKeyMessage)` and starts no
  process.
- The key appears in no argument, no log message and no `ToString`.
- `git grep -n RemovedEnvironmentVariables -- src` shows only `ProcessSpec` and its users, not the
  client.
- `dotnet build`: 0 warnings / 0 errors. `dotnet test`: no failure the baseline did not have; the
  live tests stay skipped.

## PHASE03 — Sign-in card in Settings

**Status:** TODO
**Branch:** `feature/feature-74d7-phase03-sign-in-card`

### Steps

1. `Desktop/ViewModels/Settings/AssistantSignInSettingsViewModel.cs`, `(IAssistantSignInService,
   IUserFeedback)`:
   - `Options`: "Anthropic API key", "Claude subscription" (`EditorOption<AssistantAuthentication>`);
     `SelectedOption` saves at once through `UseAsync` (not while loading), and raises `IsApiKey`,
     `IsSubscription` and `Description`.
   - `Description`: for the key, "Each message is billed to your Anthropic API account, at the
     model's price per token."; for the subscription, "The assistant uses the Claude subscription
     Claude Code is signed in with. Its usage counts against your plan's limits."
   - `ApiKey`: what the user types; never filled with the saved key. `SaveKeyCommand` (enabled when
     the box is not blank) saves, empties the box and says "The API key is saved."; an
     `ArgumentException` is shown as a warning with its message. `RemoveKeyCommand` (enabled when a
     key is saved) asks "Remove the API key" / "The assistant will not answer until you enter a key
     again." / "Remove", then removes.
   - `KeyStateText`: "A key is saved. Enter another one to replace it." or "No key is saved. Create
     one in the Claude Console (platform.claude.com), under API keys."
   - `ShowsUnencryptedWarning`: `!KeyIsEncrypted`.
   - Errors of a save go to `IUserFeedback.Error`, as in the other sections.
2. `Desktop/Views/Settings/AssistantSignInSettingsView.axaml(.cs)`: a `SettingsCardExpander`, header
   "Assistant sign-in", description "The account the assistant's messages are billed to", icon `Key`.
   - A "Sign in with" combo box (`AutomationProperties.Name`), then `Description`.
   - Shown for the key: a `TextEditor` "API key" with `PasswordChar="•"`, placeholder `sk-ant-…`, and
     "Save" and "Remove" in its action content; `KeyStateText`; "The API key is stored unencrypted
     on this system." when it is.
   - Shown for the subscription: "Sign in once in a terminal: run "claude", then "/login"."
3. `SettingsSections`, `SettingsPageViewModel` (`SignIn`), `SettingsPageView.axaml` (the card after
   `AssistantSettingsView`), `Composition/ServiceCollectionExtensions.cs` (singleton).
4. `Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs`:
   - `IsReady = status.IsReady`.
   - The summary follows `status.Authentication`. Subscription: the present texts, `OtherLoginText`
     now ending "Choose the API key under Assistant sign-in, or sign in with your subscription."
     API key: ready → "Ready: the assistant uses your Anthropic API key."; `SignInProblem` → that
     text; not installed and unreadable state as today.
   - It listens to `IAppSettingsStore.Changed` and runs the status check again when the sign-in or
     the saved key changed (posted to the UI thread; skipped while a check runs).
5. `Desktop/Views/Settings/AssistantSettingsView.axaml`: the closing caption about the subscription
   is removed (the sign-in card says it).

### Acceptance criteria

- The Settings page shows "Assistant sign-in" between "Assistant" and "Assistant file access"; on a
  fresh home it selects "Anthropic API key" and says no key is saved.
- Saving a key empties the box, updates the state text and the Assistant card's status; the key is
  never shown again. Removing asks first.
- Choosing "Claude subscription" hides the key box and is used from the next message.
- `dotnet build`: 0 warnings / 0 errors, and no `AVLN` warning in the Desktop build output.
  `dotnet test`: no failure the baseline did not have.
- Launch check: the application starts on a temporary `ENIGMA_WORKTRACKER_HOME` with no `[ERR]` or
  `[FTL]` line in its log. The card is looked at when the build machine allows driving the window;
  the completion doc says which.

## PHASE04 — Panel texts, refused key, README

**Status:** TODO
**Branch:** `feature/feature-74d7-phase04-panel-and-readme`

### Steps

1. `Assistant/AssistantEvent.cs`: `TurnCompleted` gains a last, optional `int? ApiErrorStatus = null`.
   `Assistant/Cli/ClaudeStreamParser.cs` reads `api_error_status` from the `result` line.
2. `Assistant/ClaudeCliAssistantClient.cs`: a completed turn that is an error with status 401, under
   the API-key sign-in, is yielded with its text replaced by `RefusedApiKeyMessage`: "Anthropic
   refused the API key. Check it in Settings > Assistant sign-in, or choose your Claude subscription
   there." The subscription sign-in keeps Claude Code's own text.
3. `Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs`:
   - Before the first turn the status line follows the saved sign-in: "Uses your Anthropic API key."
     / "Add your Anthropic API key in Settings to use the assistant." (no key saved) / "Uses your
     Claude subscription." It follows `IAppSettingsStore.Changed`, as the file-access badge does.
   - After `init`: a key source other than `none` gives "`<model>` · API key"; the subscription keeps
     "`<model>` · 5-hour limit: N % used".
   - The two limit notices name the account in use: the subscription's texts as today; for a key,
     "Your API key's rate limit is reached. The assistant can answer again once it resets." and
     "Your API key's rate limit is close."
4. `README.md`:
   - the opening paragraph and *Requirements*: an Anthropic API key or a Claude subscription; Claude
     Code is needed in both cases;
   - *Assistant*: "How it works" no longer says "with your Claude subscription"; a **Sign-in**
     paragraph: the two choices, the first-use default, the upgrade rule, where the key is stored
     (`settings.json`, encrypted on Windows, plain text elsewhere), that it is passed to Claude Code
     as `ANTHROPIC_API_KEY` and that a key in the environment is ignored; **File access**: "App
     folder" cannot read `settings.json`;
   - *Tests that need something external*: `WORKTRACKER_TEST_CLAUDE` uses the subscription; a row
     for `WORKTRACKER_TEST_CLAUDE_API_KEY`.
5. `packaging/linux/install.sh`: the closing note says the assistant needs Claude Code installed,
   without "and signed in".
6. Tests: `ClaudeStreamParserTests` (the status is read; absent → `null`); `ClaudeCliAssistantClientTests`
   (401 under the key → the message; 401 under the subscription and other errors → unchanged).

### Acceptance criteria

- A refused key shows the message that names Settings, not "Fix external API key".
- The panel never says "subscription" while the API key is the sign-in, and the reverse.
- `git grep -n -i "subscription" -- README.md src packaging` shows no statement that the
  subscription is the only way.
- `dotnet build`: 0 warnings / 0 errors. `dotnet test`: no failure the baseline did not have.

## Out of scope

- A direct Anthropic API client or SDK: Claude Code stays the engine.
- Checking a key against Anthropic when it is saved; showing what a conversation cost.
- An OS keychain; a key read from the application's environment.
- A custom base URL, an auth token, Bedrock, Vertex or Foundry.
- Another default model for API billing.
- A Desktop test project.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How does a key reach the model? | Claude Code, started with `ANTHROPIC_API_KEY` | Verified on 2.1.358; keeps the MCP tools, the sessions and the file-access levels | A Messages API client with its own tool loop: a rewrite of the assistant |
| What do existing installations get? | A `settings.json` without the value reads as `Subscription` | They have been using the subscription; an update must not stop a working assistant | `ApiKey` for everyone, with a release note; probing the home folder for earlier use |
| An installation with no `settings.json`? | `ApiKey` | Nothing tells it from a first use; the draft asks for the key then | Guessing from the `assistant/` folder |
| Where is the key stored? | `settings.json`, through `ISecretProtector` | The connection string's convention; no new dependency | An OS keychain; the environment only |
| Use `ANTHROPIC_API_KEY` from the application's environment? | No | A key the user never gave the app would be billed by default | A fallback when no key is saved |
| Keep removing the base URL, token and provider variables? | Yes, in both modes | A saved key must go to Anthropic only | Passing a gateway through |
| Check the key when saving? | No | No network path of the app's own today; the first message says "refused" clearly | A `GET /v1/models` call |
| What when the key sign-in has no key? | The turn fails before any process | Claude Code would fall back to the stored subscription login | Letting it run |
| `auth status` under the key sign-in? | Not run | It reports `api_key` for any value | Running it for symmetry |
| Where does the environment get decided? | One `ClaudeCliLauncher` | The client and the status check must agree, and both stay within four dependencies | A decorator around the client; the key in `ClaudeTurnOptions` |
| Where in Settings? | A card of its own | `AssistantSettingsViewModel` is at four dependencies; "Assistant file access" is the precedent | A fifth dependency; a nested view |
| Confirm before removing a key? | Yes | It cannot be shown again | No confirmation |
| Read access to `settings.json` in "App folder"? | Denied | The file now holds a key in plain text outside Windows | Leaving it readable |
| Tests for the new view model? | None | There is no Desktop test project; the logic is in the tested service | A new test project |
| Where does the README change? | PHASE04, once | The feature is whole there | Piecemeal edits per phase |
