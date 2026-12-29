# CODE-REVIEW-C717 — [Low] Several types per file

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** one per phase — `review/code-review-c717-phase01-split-core`, `review/code-review-c717-phase02-split-assistant`, `review/code-review-c717-phase03-split-desktop`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `STYLE-02`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

One top-level type per file, with a written exception for the record families.

## Finding

**Forty-seven files declare several top-level types**

**Locations**
- `src/Enigma.WorkTracker.Assistant/AssistantConversation.cs:32`
- `src/Enigma.WorkTracker.Assistant/AssistantEvent.cs:9`
- `src/Enigma.WorkTracker.Assistant/AssistantSignIn.cs:28`
- `src/Enigma.WorkTracker.Assistant/ClaudeCliAssistantClient.cs:29`
- `src/Enigma.WorkTracker.Assistant/Cli/ClaudeCliArguments.cs:24`
- `src/Enigma.WorkTracker.Assistant/Cli/ClaudeCliLauncher.cs:18`
- `src/Enigma.WorkTracker.Assistant/Cli/ClaudeCliLocator.cs:19`
- `src/Enigma.WorkTracker.Assistant/Cli/ClaudeCliStatus.cs:48`
- `src/Enigma.WorkTracker.Assistant/Cli/ProcessRunner.cs:32`
- `src/Enigma.WorkTracker.Assistant/Mcp/WorkTrackerMcpServer.cs:39`
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantFileToolService.cs:22`
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantQuestion.cs:18`
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantToolService.cs:56`
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantWorkspaceToolService.cs:43`
- `src/Enigma.WorkTracker.Assistant/Tools/BrowserLocator.cs:18`
- `src/Enigma.WorkTracker.Assistant/Tools/HtmlToPdfConverter.cs:25`
- `src/Enigma.WorkTracker.Assistant/Tools/ToolArgs.cs:25`
- `src/Enigma.WorkTracker.Assistant/Tools/ToolDtos.cs:16`
- `src/Enigma.WorkTracker.Core/AppPaths.cs:32`
- `src/Enigma.WorkTracker.Core/Domain/TaskItemStatus.cs:17`
- `src/Enigma.WorkTracker.Core/Exchange/WorkspaceExchangeService.cs:51`
- `src/Enigma.WorkTracker.Core/Reminders/Reminder.cs:20`
- `src/Enigma.WorkTracker.Core/Reminders/ReminderService.cs:22`
- `src/Enigma.WorkTracker.Core/Services/DataChanges.cs:15`
- `src/Enigma.WorkTracker.Core/Services/FollowUpService.cs:41`
- `src/Enigma.WorkTracker.Core/Services/ProjectService.cs:39`
- `src/Enigma.WorkTracker.Core/Services/TaskQuery.cs:33`
- `src/Enigma.WorkTracker.Core/Services/TaskService.cs:42`
- `src/Enigma.WorkTracker.Core/Services/TopicService.cs:45`
- `src/Enigma.WorkTracker.Core/Services/WorkspaceService.cs:15`
- `src/Enigma.WorkTracker.Core/Settings/AppSettings.cs:12`
- `src/Enigma.WorkTracker.Core/Settings/SecretProtectors.cs:23`
- `src/Enigma.WorkTracker.Core/Settings/StorageSettings.cs:14`
- `src/Enigma.WorkTracker.Core/Storage/Json/JsonFileCollection.cs:25`
- `src/Enigma.WorkTracker.Core/Storage/Repositories.cs:12`
- `src/Enigma.WorkTracker.Core/Storage/Sql/Rows.cs:23`
- `src/Enigma.WorkTracker.Core/Storage/Sql/SqlSchema.cs:14`
- `src/Enigma.WorkTracker.Core/Storage/Sql/TableDefinition.cs:26`
- `src/Enigma.WorkTracker.Core/Storage/WorkTrackerStoreFactory.cs:30`
- `src/Enigma.WorkTracker.Desktop/Navigation/EditorRequests.cs:19`
- `src/Enigma.WorkTracker.Desktop/Services/ReminderFeed.cs:20`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/ChatMessageViewModel.cs:15`
- `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/FollowUpCardViewModel.cs:19`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/WorkspaceNodeViewModel.cs:21`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs:26`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/TaskRowViewModel.cs:20`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml.cs:52`

**Why it matters** — an interface and its implementation, or a family of records, share a file in 47 places (each location is the line of the second type), so a type is not found by its file name and the largest files grow towards the 500-line mark; none passes it today. Applied consistently across the three projects: one divergence, not 47 defects.

**Recommended fix** — decide the convention once: one top-level type per file, with the interface in its own file beside the implementation, and a written exception for the record families (`AssistantEvent.cs`, `ToolDtos.cs`, `ToolArgs.cs`, `Rows.cs`).

**Rule** — review-standards `reference/style.md` §Usings and files.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- Built last: every other item edits these files.
- Moves only: no member changes. The review names the exceptions: `AssistantEvent.cs`,
  `ToolDtos.cs`, `ToolArgs.cs`, `Rows.cs`.
- No behaviour, text or file format changes beyond what the objective says.

## PHASE01 — Split the Core files

**Status:** DONE

### Steps

1. One file per top-level type, named after it, beside the original; the convention and its
   exceptions written in the README's project section.

### Acceptance criteria

- Each file of Core holds one top-level type, `Rows.cs` excepted.
- `git diff` shows moves only.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE02 — Split the Assistant files

**Status:** DONE

### Steps

1. The same for the Assistant project, except `AssistantEvent.cs`, `ToolDtos.cs` and `ToolArgs.cs`.

### Acceptance criteria

- Each file of Assistant holds one top-level type, the three exceptions aside.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE03 — Split the Desktop files

**Status:** TODO

### Steps

1. The same for the Desktop project, new files of this run included.
2. A search over `src/` for files with several top-level types confirms the end state.

### Acceptance criteria

- The search finds the four exceptions and nothing else.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The test projects.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Split at all, or write down the present habit? | Split | It is the review's recommendation, and the largest files shrink | Documenting "interface beside its implementation" |
