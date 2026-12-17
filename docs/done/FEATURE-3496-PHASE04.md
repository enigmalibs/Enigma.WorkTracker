# FEATURE-3496-PHASE04 — File tools

## Summary

The `save_pdf` back end is ported from Beacon with its behaviour unchanged:
- **`AssistantFileToolService`** obeys the file-access level read at each call. It refuses with "File
  access is turned off…" when the level is Off. App folder confines paths to the files folder, and
  relative paths are taken from there. Unlimited allows any path, except the protected parts of the
  home folder.
- **`HtmlToPdfConverter`** prints with the installed headless Edge or Chrome.
- **`BrowserLocator`** finds that browser.
- **`SavedFileDto`** joins `ToolDtos.cs`, and the test fake `WorkTrackerServices` gains `PdfConverter` and
  `FileTools`.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantFileToolService.cs`, `HtmlToPdfConverter.cs`,
  `BrowserLocator.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Fakes/FakePdfConverter.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Tools/AssistantFileToolServiceTests.cs`,
  `BrowserLocatorTests.cs`, `HeadlessBrowserPdfConverterTests.cs`

Modified:
- `src/Enigma.WorkTracker.Assistant/Tools/ToolDtos.cs`
- `tests/Enigma.WorkTracker.Assistant.UnitTests/Fakes/WorkTrackerServices.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-3496.md`

## Deviations & follow-ups

- **Renaming only.** The ported files differ from Beacon's only by the porting rules (namespace,
  `WORKTRACKER_TEST_BROWSER`).
- **Live test not run.** The live browser test `HeadlessBrowserPdfConverterTests.ARealBrowser_MakesAPdf`
  is skipped: `WORKTRACKER_TEST_BROWSER` is not set, as the plan requires. Printing with a real browser
  is therefore not verified here.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| — | No decision was needed: a straight port | — |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings, 0 errors.
- `dotnet test`, green on the first run with no fix cycle: total 604, succeeded 534, failed 0,
  skipped 70.
  - The Assistant project has 201 tests and skips 1, the live browser test.
  - The other 69 skips are the Core server contract classes, as before.
- **Refusal test:** `AssistantFileToolServiceTests.FileAccessOff_IsRefused_AndNothingIsConverted`
  runs with the default settings (file access `None`), expects
  `AssistantFileToolService.DisabledMessage`, and checks the converter was never called.
- **§7 sweep:** nothing describes the file tools yet, so nothing to edit.
