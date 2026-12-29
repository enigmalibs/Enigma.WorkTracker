# CODE-REVIEW-959F — [Medium] Services know page ViewModels

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-959f-break-the-cycle`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-02`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

No service resolves or takes a concrete page ViewModel, and the container has no hidden cycle.

## Finding

**Services depend on concrete page ViewModels, one of them through the service provider**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Navigation/PageNavigator.cs:112`
- `src/Enigma.WorkTracker.Desktop/Services/AssistantAppContext.cs:15`

**Why it matters** — `PageNavigator` resolves `AssistantPanelViewModel` from `IServiceProvider` at call time and `AssistantAppContext` takes `TopicPageViewModel`. Together they close a cycle — navigator, assistant panel, app context, topic page, navigator — that constructor injection would refuse at startup. The dependency is invisible in the constructors, cannot be faked in a test, and a lifetime change breaks it only at run time.

**Recommended fix** — break the cycle with two narrow abstractions owned by neither ViewModel: an assistant launcher (`Open(string prompt)`) that the panel implements and the navigator injects, and a current-topic service (id, location, active flag) that the topic page updates and `AssistantAppContext` reads.

**Rule** — review-standards `reference/solid.md` §Dependency inversion; dotnet-di-design.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- The cycle: navigator, assistant panel, app context, topic page, navigator.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. A current-topic service (id, location, whether it is on screen) that the topic page updates and
   `AssistantAppContext` reads.
2. An assistant launcher (`Open(prompt)`) the navigator injects and the panel listens to.
3. `PageNavigator` keeps `IServiceProvider` only if it needs it to create pages, behind a page
   factory.
4. A test that builds the whole Desktop container with `ValidateOnBuild` and resolves every page.

## Acceptance criteria

- `Services/` and `Navigation/` name no type of `ViewModels.Pages` or `AssistantPanelViewModel` as a
  dependency.
- The container validates on build.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The panel's own size: `SOLID-10` (`CODE-REVIEW-2661`).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Does the panel implement the launcher, as the review says? | The launcher is a small object of its own that the panel subscribes to | Injecting the panel itself into the navigator would close the cycle again | The panel as the implementation |
