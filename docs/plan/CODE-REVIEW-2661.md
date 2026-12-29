# CODE-REVIEW-2661 — [Medium] Assistant panel class too big

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-2661-turn-runner`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-10`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

Running a turn is a class of its own, tested without the panel.

## Finding

**`AssistantPanelViewModel` is a 464-line class with a 120-line turn method**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs:50`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs:257-376`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs:404-430`

**Why it matters** — one class owns the panel's state and commands, runs a turn and maps every stream event to chat messages, drives the question flow, words the sign-in and usage notices and reacts to settings changes. Each of those changes for a different reason, and the turn logic — the part most likely to break when the CLI's event stream changes — can be tested only through the whole ViewModel.

**Recommended fix** — extract the turn runner (event to message mapping, question handling, cancellation) into its own class the ViewModel delegates to, and move the three `internal static` describe functions to `Presentation/`; the ViewModel keeps state and commands.

**Rule** — review-standards `reference/solid.md` §Single responsibility.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `RunTurnAsync` is about 120 lines; the three describe functions are pure and tested since
  `TEST-01` (`CODE-REVIEW-948A`).
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. A turn runner maps the conversation's events to chat messages, tool activities and questions, and
   handles cancellation and failure; the ViewModel keeps state and commands.
2. `LimitNotice`, `DescribeSignIn` and `DescribeLastTurn` move to `Presentation/`, their tests with
   them.
3. Tests of the runner over a scripted conversation: text, tools, question, refused key, cancelled,
   failed.

## Acceptance criteria

- `AssistantPanelViewModel` holds no event mapping.
- No method of either class is longer than about 40 lines.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Batching the streamed text: `PERF-06` (`CODE-REVIEW-0952`).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One runner per turn or one for the panel? | One for the panel, stateless between turns | The state of a turn is its messages, which the panel owns | A new object per turn |
