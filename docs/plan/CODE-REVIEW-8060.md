# CODE-REVIEW-8060 — [Medium] Unexplained ! operators

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-8060-null-forgiving`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `STYLE-01`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

No null-forgiving operator is left in the product code without a stated reason.

## Finding

**Ten null-forgiving operators without a stated reason**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/ExchangeNodeViewModel.cs:86`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/ExchangeNodeViewModel.cs:98`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/ExchangeNodeViewModel.cs:106`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/ExchangeNodeViewModel.cs:108`
- `src/Enigma.WorkTracker.Core/Exchange/ExchangeTree.cs:104`
- `src/Enigma.WorkTracker.Core/Exchange/ExchangeTree.cs:107`
- `src/Enigma.WorkTracker.Core/Exchange/ExchangeTree.cs:110`
- `src/Enigma.WorkTracker.Core/Exchange/ExchangeTree.cs:113`
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantQuestion.cs:66`
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantFileToolService.cs:71`

**Why it matters** — the house rule allows `!` only with a commented justification, and none of the ten has one. Eight exist because `ExchangeNode` carries four nullable payloads selected by `Kind` (SOLID-06): the compiler cannot check that the right one is set, and a wrong pair is a `NullReferenceException` in the middle of an import or an export.

**Recommended fix** — remove the need rather than comment it: the `ExchangeNode` hierarchy of SOLID-06 for the eight, and a null check or an `is { }` pattern at the two Assistant sites.

**Rule** — dotnet-solution-setup *csproj defaults*; review-standards `reference/style.md` §Suppressions and warnings.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- Built after `SOLID-06` (`CODE-REVIEW-E98F`), whose first phase removes eight of the ten.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `AssistantQuestion.Validate`: check the option for null once, before reading it.
2. `AssistantFileToolService.SavePdfAsync`: take the PDF's folder through a pattern and report a
   path without one.
3. Search `src/` for any other `!` operator; remove it or state its reason.
4. A test for a null option and for a PDF path without a folder.

## Acceptance criteria

- No uncommented `!` operator in `src/`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The test projects.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What about `!` elsewhere in `src/`? | The same rule, checked by search | The finding is about the rule, not two lines | Only the listed sites |
