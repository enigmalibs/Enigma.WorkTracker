# FEATURE-DDAB — Shell window and its settings

**Status:** IN PROGRESS
**Type:** FEATURE
**Run:** feature/2027-01-02-shell-window-editors

## Objective

The application's window is the `ShellWindow` of Enigma.Avalonia.Desktop 1.6.0: it draws its own title bar, with
the application's icon and title on the left and three buttons on the right (light or dark theme, About,
Settings), and a narrow navigation bar on the left. A *Shell* section of the Settings page changes all of it, and
the choices are saved.

## Context & constraints

- Enigma.Avalonia.Desktop is at 1.4.0. 1.5.0 added the shell, the display modes of the navigation rail and a new
  look for the rail and the editors; 1.6.0 added `ShellTitleBarButton` and the rounded corners. No dependency moves.
  Reference: `docs/guides/shell.md` of Enigma.Avalonia, and its showcase (`MainWindow`, `ShellRegions`).
- Today `MainWindow` is a plain `Window`: the rail, the page, the assistant's strip and panel on the right edge,
  and the three hosts of the dialogs, overlays and info bars.
- **The application has no menu bar and no status bar.** None is added.
- **The shell's right panel is not used**, by request: the assistant's strip and panel stay in the window's
  own content, with their resize grip.
- With a `Service`, `AddNavigationBar` makes the page the window's whole content, which leaves no place for the
  assistant. The rail is therefore added without one and bound to the navigation service by the window.
- `AddNavigationBar` turns the rail and moves its separator with the side it is on; a rail placed in the markup
  would not.
- `CornerRadius` works where Avalonia draws the frame, on X11. Windows and macOS draw their own corners.
- The library's authors have run the shell on Linux with X11 only. Windows is this application's main platform:
  the release notes and the completion doc must ask for a check there.
- Core knows nothing of Avalonia: the settings have enums of their own.
- `AppearanceSettingsViewModel` (the theme) and the new Shell section are singletons the window binds to as well,
  so the title bar and the Settings page can never disagree.

## PHASE01 — Enigma.Avalonia.Desktop 1.6.0

**Status:** DONE

1. `Directory.Packages.props`: 1.4.0 → 1.6.0.
2. Compare the library's card theme with the copy in `Styles/WorkCard.axaml`, and the styles of `AppStyles.axaml`
   with the new templates of the rail and the editors.
3. Renders of the main views in Dark and Light, 1.4.0 against 1.6.0: only the rail and the editors differ.

Accepted when the build has no warning, the suite passes, and step 3 shows no unwanted change.

## PHASE02 — The main window is the shell

**Status:** DONE

1. `MainWindow` derives from `ShellWindow`: the icon before the title, `CornerRadius` 8, no background of its own.
2. The rail is added with `AddNavigationBar`, on the left, `SmallIconWithTooltip`, and bound to the navigation
   service.
3. The window's content is the page with the assistant's strip and panel. The panel's width is computed from the
   room the content has, so it holds for any place and width of the rail.
4. `App` and the headless test shell register the shell's own hosts; the dialog keeps its sizes.
5. Tests: the window is a shell with the rail on the left in that mode, no menu, no status bar and no right panel;
   selecting an entry shows its page; the assistant still opens in the content and its width is bounded.

Accepted when those tests pass and the keyboard shortcuts (F5, Ctrl+Shift+A) still work.

## PHASE03 — Title bar buttons

**Status:** TODO

1. `IThemeService` tells whether the dark theme is on screen, and when that changes.
2. `TitleBarViewModel`: switch between light and dark (through the Appearance section, which applies and saves),
   show About, go to Settings.
3. Three `ShellTitleBarButton`s with an icon, a tooltip and an accessible name. The theme's icon and tooltip say
   what a click gives.
4. Tests: each command; from *System* the button goes to the opposite of what is shown; the Settings page follows;
   the three buttons are in the window.

Accepted when those tests pass.

## PHASE04 — Shell settings section

**Status:** TODO

1. Core: `ShellSettings` in `AppSettings` (`settings.json`, `shell`): the side of the navigation bar, how its
   entries are drawn, and whether the title bar shows the icon, the title and each of the three buttons. A file
   without it, or with `null`, reads as the defaults.
2. `ShellSettingsViewModel`, a settings section: every change is applied to the window at once and saved; a failed
   save is shown.
3. `ShellSettingsView`, a *Shell* card after *Theme*; the window binds to the same object.
4. README: the title bar, the navigation bar and the section.
5. Tests: defaults, round trip and old files in Core; each setting applied, saved and, when the save fails,
   reported; in the window, each setting changes what is on screen; the view is covered by `ViewLoadTests`.

Accepted when those tests pass and renders of the four sides and of the section look right in Dark and Light.

## Out of scope

- A menu bar, a status bar, the shell's right panel.
- A setting for the corner radius: it would do nothing on Windows and macOS.
- Remembering the window's size and place.
- Any change in Enigma.Avalonia.Desktop itself.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| A menu or a status bar? | Neither | The request adds them only to an application that has one; this one does not | New ones |
| The assistant panel | Stays in the content, unchanged | The request forbids the shell's right panel | `AddRightPanel`; the strip alone in the title bar |
| The rail: service, markup or bound by the window? | Added by `AddNavigationBar`, bound by the window | The only way to have both the assistant beside the page and the shell turning the rail | `Service`; the rail in the markup, with the side's rules copied |
| What does the theme button do from *System*? | Goes to the opposite of what is shown, and saves Light or Dark | A switch must change something at each click; *System* stays in Settings | Cycling through the three, where one click can change nothing |
| What can the Shell section change? | Side and style of the navigation bar; icon, title and the three buttons of the title bar | "All that" of the request which exists in this application | Only the navigation; the corners too |
| Can the Settings button be hidden? | Yes | The navigation bar always has Settings, so nobody is locked out | Keeping it always |
| Corner radius | 8, written in the window | Small, and the radius of the library's dialogs and cards | 4; 12; a custom frame on Windows |
| Name of the section | *Shell* | The request's word | *Window* |
| One phase or four? | Four | Each can be reviewed alone | One |
