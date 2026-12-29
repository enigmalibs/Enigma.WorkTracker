# CODE-REVIEW-81F1 — [Medium] Repeated markup

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** one per phase — `review/code-review-81f1-phase01-shared-styles`, `review/code-review-81f1-phase02-icon-label`, `review/code-review-81f1-phase03-shared-parts`, `review/code-review-81f1-phase04-shared-templates`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `XAML-02`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

Each repeated block of markup is defined once.

## Finding

**Repeated markup that should be a style, a template or a control**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:10-15`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:71-103`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:132-135`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:143-150`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:164-197`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:200-207`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:227-230`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:237-240`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:247-250`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:261-266`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:270`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:272-275`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:283-290`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:304-311`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:61-66`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:78-97`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:189`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:192-197`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:205-235`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:273`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:276-281`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml:23-35`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml:48-51`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml:80-103`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml:163-166`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml:178-183`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml:185`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/FollowUpEditorPageView.axaml:23-71`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TaskEditorPageView.axaml:30-78`
- `src/Enigma.WorkTracker.Desktop/Views/Assistant/AssistantPanelView.axaml:17-23`
- `src/Enigma.WorkTracker.Desktop/Views/Assistant/AssistantPanelView.axaml:193-199`
- `src/Enigma.WorkTracker.Desktop/Views/Assistant/AssistantPanelView.axaml:212-218`
- `src/Enigma.WorkTracker.Desktop/Views/Exchange/ExchangeDialogView.axaml:9-12`
- `src/Enigma.WorkTracker.Desktop/Views/Projects/ProjectEditorView.axaml:8-22`
- `src/Enigma.WorkTracker.Desktop/Views/Projects/TopicEditorView.axaml:8-29`
- `src/Enigma.WorkTracker.Desktop/Views/Settings/AssistantFileAccessSettingsView.axaml:38-41`
- `src/Enigma.WorkTracker.Desktop/Styles/AppStyles.axaml:79-92`

**Why it matters** — the same blocks are typed again wherever they are needed: a drop placeholder four times, an icon-and-label button content twelve times, the error line seven times, the empty-state caption seven times, the editor header in both editor pages, the project and the topic context menus, the two section toolbars of the topic page. A visual change — a spacing, an icon size, a wording — has to be made in up to twelve places, and the copies drift.

**Recommended fix** — hoist each group once: `Style` selectors in `Styles/AppStyles.axaml` for the error line, the empty-state caption, the placeholder and the link button, with `Border.question-card` reusing `Border.card`; a small icon-and-label control for button contents; one editor-header user control shared by the two editor pages and one named-editor form shared by the project and topic dialogs; one resource for the node context menu, one template for the question option and one for the dashboard count tile.

**Rule** — review-standards `reference/xaml.md` §Redundancy.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- The headless view tests of `TEST-01` (`CODE-REVIEW-948A`) load every view touched here.
- `XAML-01` (`CODE-REVIEW-69FE`) marked the parts of the project and topic rows; the marks must
  survive.
- No behaviour, text or file format changes beyond what the objective says.

## PHASE01 — Styles for the repeated groups

**Status:** DONE

### Steps

1. In `Styles/AppStyles.axaml`: the error line, the empty-state caption, the drop placeholder and
   the link button; `Border.question-card` reuses `Border.card`.
2. Replace the copies in every view of the finding.

### Acceptance criteria

- Each of these groups of setters appears once.
- The off-screen render of the pages is unchanged.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE02 — Icon-and-label control

**Status:** TODO

### Steps

1. A small templated control (icon, text) for button contents, used at every place of the finding.
2. Its text is what a screen reader reads for the button.

### Acceptance criteria

- No `StackPanel` of an icon and a `TextBlock` is left as a button's content.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE03 — Shared editor header, form and node menu

**Status:** TODO

### Steps

1. One user control for the header of the two editor pages; one named-item form for the project and
   topic dialogs; one definition of the node context menu.

### Acceptance criteria

- The two editor pages, the two dialogs and the two menus have no block in common left.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE04 — Templates for repeated items

**Status:** TODO

### Steps

1. One template for the question option, one for the dashboard's count tile, one toolbar for the two
   sections of the topic page.
2. Go through the finding's list and record any location left as it is, with the reason.

### Acceptance criteria

- Every location of the finding is closed or explained in the completion record.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Any change of look.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How is "no change of look" checked? | Off-screen renders of the pages before and after, kept in the scratchpad | No tool can drive a window on the build machine | Reading the markup only |
