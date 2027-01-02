# FEATURE-82CB — Library editors for long texts

**Status:** DONE
**Type:** FEATURE
**Run:** feature/2027-01-02-shell-window-editors

## Objective

Every text field of the application is an editor of Enigma.Avalonia.Desktop, so that they share one look and one
behaviour.

## Context & constraints

- The single-line fields and the numbers are library editors already. Three plain `TextBox`es are left: the
  description of a task, the description of a follow-up, and the message box of the assistant.
- `MultiLineTextEditor` is the matching editor. Its template is a `StackPanel`: the field is as tall as its text,
  does not fill the room it is given, and a text taller than that room is cut off, without a scroll bar. The two
  descriptions fill the rest of their page, and the message box stops at 160 px: each needs to fill, or to scroll.
- Date and time pickers and lists of choices have no editor in the library.

## Steps

1. Measure the above in a render before working around it.
2. A control theme for an editor that fills its room and scrolls, based on the library's so that its colours and
   states stay the library's; only the template's layout is the application's.
3. Use it for the two descriptions and the message box. Kept as they are: Tab writes a tab in a follow-up's
   description, its fixed-width font, Enter sends a message and Shift+Enter breaks the line, the context menu.
4. Tests: no plain `TextBox` is left in the application's views; a long description scrolls inside a field that
   fills its page; the message box grows with its text, then scrolls at its limit.

## Acceptance criteria

- The tests of step 4 pass, and the existing tests of the three views are unchanged and pass.
- Renders of the three views, empty and with a long text, look right in Dark and Light.

## Out of scope

- Changing Enigma.Avalonia.Desktop: the layout of `MultiLineTextEditor` is reported as a follow-up.
- `CalendarDatePicker`, `TimePicker`, `ComboBox`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Convert the three boxes although the editor does not fill? | Yes, with a control theme of the application | One look for every field; `WorkCard` sets the precedent of a theme based on the library's | Leaving them as `TextBox`; a fixed number of lines, which wastes the page |
| Date and time pickers | Unchanged | The library has no editor for them | A text editor that parses dates |
