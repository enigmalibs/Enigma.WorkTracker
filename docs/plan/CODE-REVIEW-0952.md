# CODE-REVIEW-0952 — [Low] Chat text rebuilt per delta

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-0952-buffered-text`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `PERF-06`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

A long answer costs time in proportion to its length.

## Finding

**The chat answer is rebuilt by string concatenation on every streamed delta**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/ChatMessageViewModel.cs:99`

**Why it matters** — `Text += text` copies the whole answer for each delta and raises `PropertyChanged`, and the message template binds that text to a text block and to the Markdown view (`Views/Assistant/AssistantPanelView.axaml:174-178`); the cost of a long answer grows with the square of its length.

**Recommended fix** — accumulate in a `StringBuilder` and publish `Text` a few times per second at most, with a final publish when the turn ends.

**Rule** — review-standards `reference/performance.md` §Allocations and strings.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- The message binds its text to a text block while streaming and to the Markdown view at the end.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `ChatMessageViewModel` appends to a `StringBuilder` and publishes `Text` at most a few times per
   second, with a last publish when the turn ends, fails or is cancelled.
2. Tests with the manual clock: nothing lost, few notifications.

## Acceptance criteria

- 1,000 deltas in one second raise at most a handful of `Text` changes, and the final text is
  complete.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Who owns the timer? | The turn runner | It knows when the turn ends | Each message |
