# FEATURE-E378 — Pastel topic link on the dashboard

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-e378-pastel-topic-link`
**Run:** feature/2026-12-18-feature-e378-plus-3

## Objective

On the Dashboard, the "Project › Topic" link under a reminder is drawn in the theme accent
(`#3574F0`). On the dark card that blue is harsh and hard to read. Draw the link in a softer, pastel
blue that stays legible in both themes. Nothing else on the Dashboard changes.

## Context & constraints

- The link is the `Button` with `Classes="link"` in
  `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml`. Its colour comes from the
  `Button.link` style at the top of that file:
  `<Setter Property="Foreground" Value="{DynamicResource EnigmaAccentBrush}" />`.
- `EnigmaAccentBrush` belongs to `Enigma.Avalonia.Desktop` and is used by focus rings and accent
  buttons. **Do not override any `Enigma*` key.** The link gets its own resource.
- Theme colours follow the pattern of `Enigma.Avalonia.Desktop`: a `Color` per theme variant in
  `ResourceDictionary.ThemeDictionaries`, and one `SolidColorBrush` whose `Color` is a
  `{DynamicResource …Color}`. The brush is always referenced with `{DynamicResource}`, never
  `StaticResource`.
- `src/Enigma.WorkTracker.Desktop/App.axaml` merges one dictionary today:
  `avares://Enigma.Avalonia.Desktop/Themes/Fluent.axaml`.
- Desktop rules of this repository: `dotnet build` ends with 0 warnings (the `AVLN` XAML warnings
  included) and 0 errors.

## Decisions

- The colours are `#8AB4F8` in the dark theme and `#3A66B8` in the light theme.
- The link keeps its colour when hovered and pressed; the underline on hover stays.
- The resource keys are `WorkTrackerLinkColor` and `WorkTrackerLinkBrush`, in a new dictionary
  `Styles/AppColors.axaml`.

## Steps

1. Create `src/Enigma.WorkTracker.Desktop/Styles/AppColors.axaml` with exactly this content:
   ```xml
   <ResourceDictionary xmlns="https://github.com/avaloniaui"
                       xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
     <!-- The application's own colours. Colours are theme-scoped and brushes are not, as in
          Enigma.Avalonia.Desktop: one brush per key whose Color follows the active variant. -->
     <ResourceDictionary.ThemeDictionaries>
       <ResourceDictionary x:Key="Dark">
         <Color x:Key="WorkTrackerLinkColor">#8AB4F8</Color>
       </ResourceDictionary>
       <ResourceDictionary x:Key="Light">
         <Color x:Key="WorkTrackerLinkColor">#3A66B8</Color>
       </ResourceDictionary>
     </ResourceDictionary.ThemeDictionaries>

     <!-- A link to another place of the app. -->
     <SolidColorBrush x:Key="WorkTrackerLinkBrush" Color="{DynamicResource WorkTrackerLinkColor}" />
   </ResourceDictionary>
   ```
2. In `src/Enigma.WorkTracker.Desktop/App.axaml`, add a second line inside
   `ResourceDictionary.MergedDictionaries`, **after** the `Fluent.axaml` line:
   ```xml
   <ResourceInclude Source="avares://Enigma.WorkTracker.Desktop/Styles/AppColors.axaml" />
   ```
3. In `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml`:
   - In the `Button.link` style, replace `{DynamicResource EnigmaAccentBrush}` by
     `{DynamicResource WorkTrackerLinkBrush}`.
   - In the style whose selector is
     `Button.link:pointerover /template/ ContentPresenter#PART_ContentPresenter, Button.link:pressed /template/ ContentPresenter#PART_ContentPresenter`,
     add a second setter after the `Background` one:
     `<Setter Property="Foreground" Value="{DynamicResource WorkTrackerLinkBrush}" />`.
   - Change nothing else in the file.

## Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- Launch check (PowerShell, repository root): start
  `src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe` with
  `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, wait 8 seconds, the process is still
  running; stop it; the newest log file holds no Error or Fatal entry. Without a display, record the
  check as not run.
- A search for `EnigmaAccentBrush` in `Views/Pages/DashboardPageView.axaml` finds nothing.
- A search for `WorkTrackerLinkBrush` in `src/` finds three lines: its definition in
  `Styles/AppColors.axaml` and the two setters in `DashboardPageView.axaml`.
- `git diff --stat` lists three files: `App.axaml`, `Styles/AppColors.axaml`,
  `Views/Pages/DashboardPageView.axaml`, plus the workflow documents.

## Out of scope

- Any other colour, control or layout of the Dashboard.
- Using the new brush on other pages.
- Overriding `EnigmaAccentBrush`, which would also change focus rings and accent buttons.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which blue? | `#8AB4F8` (dark theme), `#3A66B8` (light theme) | On the card backgrounds they give a contrast of about 6.5:1 and 4.7:1; the accent gives about 3.2:1 on the dark card, which is why it reads badly | One colour for both themes: a pastel that reads on the dark card is too pale on the light one |
| Is the light-theme colour really pastel? | No: it is a softer, less saturated blue | A true pastel on a light card falls under the 4.5:1 text contrast | A pale blue in the light theme: illegible |
| Where to define the colour? | A new `Styles/AppColors.axaml`, merged after `Fluent.axaml` | The same structure as the library's own colours, and a place for the next application colour | A hard-coded hex in the style: it could not follow a theme switch. Overriding `EnigmaAccentBrush`: it changes every accent in the app |
| Colour when hovered or pressed? | The same pastel blue, with the existing underline | The draft asks for the link's colour only; a link that changes colour under the pointer would be a second change | A lighter hover colour: not asked |
| Move the `Button.link` style to `AppStyles.axaml`? | No | Only the Dashboard uses it | Moving it now for a reuse that does not exist yet |
