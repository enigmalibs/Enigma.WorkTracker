# CODE-REVIEW-C2F6 — [Medium] Long lists not virtualised

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-c2f6-virtualised-lists`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `PERF-03`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

The task list, the timeline and the chat build only the items on screen.

## Finding

**The task list, the timeline and the chat are not virtualised**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:99-100`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:237-238`
- `src/Enigma.WorkTracker.Desktop/Views/Assistant/AssistantPanelView.axaml:144-145`

**Why it matters** — each is an `ItemsControl` inside a `ScrollViewer`, so every item is realised at once: a topic with some hundreds of follow-ups builds as many cards, each with a Markdown view over a description that may be very long, on every reload, and a long conversation keeps the visual tree of every message alive.

**Recommended fix** — give the three lists a virtualising host: a `ListBox` with selection styled away, or an `ItemsControl` whose `ItemsPanel` is a `VirtualizingStackPanel`. Leave the dashboard's reorder list as it is: its gesture needs realised containers.

**Rule** — review-standards `reference/performance.md` §Startup and UI.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `TopicPageView.axaml.cs` reads the lists' extents to share the height between stacked sections; a
  virtualised extent is an estimate.
- The chat scrolls to its end while an answer streams.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. Give the three lists an `ItemsPanel` that virtualises, keeping the page's scroll viewer as its
   scroller.
2. Check: the stacked split, follow-the-end in the chat, expanding a timeline card while scrolled,
   keyboard focus.
3. Headless tests: with 500 items far fewer containers are realised; the chat ends at its last
   message.

## Acceptance criteria

- 500 follow-ups realise only the visible cards and a small margin.
- The dashboard's list is unchanged.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The dashboard and the projects page, whose drag gesture needs realised rows.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| `ListBox` or `ItemsControl`? | `ItemsControl` with a virtualising panel | No selection to style away, and the item templates stay | `ListBox` |
