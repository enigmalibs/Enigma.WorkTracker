# CODE-REVIEW-6432 — [Low] Literals and no-op attributes

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-6432-literals`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `XAML-03`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

The literals of the finding become resources or come from the code that owns them.

## Finding

**Hard-coded literals and no-op attributes in markup**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:52`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:55`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml:109`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:77`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:126-133`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml:204`
- `src/Enigma.WorkTracker.Desktop/Styles/WorkCard.axaml:68`

**Why it matters** — the drag shadow `#50000000` is written twice and does not follow the theme; the eight status names of the task menu are typed in the view although `Presentation/DisplayText.cs:10` already maps each status to its label, so a renamed status shows two wordings; `IsVisible="True"` and `Margin="0"` restate defaults; one icon is raw path data.

**Recommended fix** — one shadow resource in `Styles/AppStyles.axaml`; build the status menu from the `TaskItemStatus` values and `DisplayText.Label`; replace the path data with a Phosphor icon or a named geometry resource; delete the three no-op attributes.

**Rule** — review-standards `reference/xaml.md` §Resources, §Redundancy.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `DisplayText.Label` names each status.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. One shadow resource per theme, used by both ghosts.
2. The status menu is built from the `TaskItemStatus` values and `DisplayText`.
3. The raw path data becomes a Phosphor icon or a named geometry; the no-op attributes go.

## Acceptance criteria

- No location of the finding is left.
- The status menu shows the same eight entries in the same order.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where does the menu's list live? | On the row ViewModel's side, as options with label and value | The view then has one template | A converter per item |
