# CODE-REVIEW-C717-PHASE02 — [Low] Split the Assistant files

## Summary

Each file of the Assistant holds one top-level type and has its name; `AssistantEvent.cs`, `ToolArgs.cs` and
`ToolDtos.cs` keep their families of records.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Assistant/`: `AssistantSignInService.cs`, `IAssistantClient.cs`,
  `IAssistantConversation.cs`, `IAssistantSignInService.cs`; `src/Enigma.WorkTracker.Assistant/Cli/`:
  `ClaudeCliStatusService.cs`, `ClaudeCliTarget.cs`, `ClaudeTurnOptions.cs`, `IClaudeCliLauncher.cs`,
  `IClaudeCliLocator.cs`, `IClaudeCliStatusService.cs`, `IProcessRunner.cs`, `IRunningProcess.cs`,
  `ProcessSpec.cs`, `SystemProcessRunner.cs`; `src/Enigma.WorkTracker.Assistant/Mcp/`:
  `IAssistantEndpoint.cs`; `src/Enigma.WorkTracker.Assistant/Tools/`: `HeadlessBrowserPdfConverter.cs`,
  `IAssistantFileToolService.cs`, `IAssistantToolService.cs`, `IAssistantWorkspaceToolService.cs`,
  `IBrowserLocator.cs`, `IHtmlToPdfConverter.cs`, `QuestionOptionArgs.cs`, `ValidQuestion.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-C717.md`; `src/Enigma.WorkTracker.Assistant/`:
  `AssistantConversation.cs`, `AssistantSignIn.cs`, `ClaudeCliAssistantClient.cs`;
  `src/Enigma.WorkTracker.Assistant/Cli/`: `ClaudeCliArguments.cs`, `ClaudeCliLauncher.cs`,
  `ClaudeCliLocator.cs`, `ClaudeCliStatus.cs`; `src/Enigma.WorkTracker.Assistant/Mcp/`:
  `WorkTrackerMcpServer.cs`; `src/Enigma.WorkTracker.Assistant/Tools/`: `AssistantFileToolService.cs`,
  `AssistantQuestion.cs`, `AssistantToolService.cs`, `AssistantWorkspaceToolService.cs`, `BrowserLocator.cs`
- Deleted: `src/Enigma.WorkTracker.Assistant/Cli/`: `ProcessRunner.cs`;
  `src/Enigma.WorkTracker.Assistant/Tools/`: `HtmlToPdfConverter.cs`

## Deviations & follow-ups

- Two files whose name was no type's are gone: `Cli/ProcessRunner.cs` and `Tools/HtmlToPdfConverter.cs`.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1329 total, 1221 passed, 108 skipped, 0 failed.
- The lines of code are the same before and after, `using` and `namespace` lines aside.
- Built once with documentation on: every reference in the comments still resolves.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
