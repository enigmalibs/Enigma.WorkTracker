# CODE-REVIEW-B51A — [Medium] Length limits written 3 times

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-b51a-domain-limits`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-08`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

Each length limit is defined once, in Core, and used by the services, the forms and the views.

## Finding

**Length limits are written three times: domain rules, ViewModel attributes, XAML**

**Locations**
- `src/Enigma.WorkTracker.Core/Services/DomainRules.cs:10-16`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/NamedEditorViewModel.cs:13`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/NamedEditorViewModel.cs:26`
- `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/FollowUpEditorViewModel.cs:32`
- `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/FollowUpEditorViewModel.cs:111`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/TaskEditorViewModel.cs:35`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/FollowUpEditorPageView.axaml:49`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TaskEditorPageView.axaml:56`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TaskEditorPageView.axaml:113`
- `src/Enigma.WorkTracker.Desktop/Views/Projects/ProjectEditorView.axaml:15`
- `src/Enigma.WorkTracker.Desktop/Views/Projects/TopicEditorView.axaml:15`

**Why it matters** — 100, 200, 20,000 and 500,000 are `internal` constants in Core and literals in the validation attributes, in their error messages and in the `MaxLength` of the text boxes. Changing a limit in Core leaves a form that accepts what the service rejects, or refuses what it would accept, and nothing fails at build time.

**Recommended fix** — make the limits public constants in Core; reference them from the attributes and, with `{x:Static}`, from the XAML; build the messages from the same constants.

**Rule** — review-standards `reference/solid.md` §Open/closed (variants that differ by a constant), `reference/xaml.md` §Resources.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `DomainRules` is internal; the forms use `[MaxLength(100, ErrorMessage = "…100…")]`, the views a
  literal `MaxLength`.
- `SqlSchema` writes the column widths too. They are the schema as created: changing one needs a
  migration.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `Domain/DomainLimits.cs` (public constants); `DomainRules` and `ExchangeValidator` read them.
2. Validation attributes take the constants; messages use the attribute's own placeholder, so the
   number is written nowhere else.
3. Views take them with `{x:Static}`.
4. A test that every bounded column is at least as wide as its limit.

## Acceptance criteria

- No 100, 200, 20000 or 500000 limit literal in Desktop's ViewModels or views.
- A limit raised in Core beyond its column fails a test.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Changing any limit.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Use the constants in `SqlSchema`? | No, a test compares them | Migration 1 must stay what it was; a silent width change would never reach existing databases | Reference the constants |
