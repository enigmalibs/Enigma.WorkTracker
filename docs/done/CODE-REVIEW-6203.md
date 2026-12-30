# CODE-REVIEW-6203 — [High] PDF tool reads files and network

## Summary

The browser that prints assistant-written HTML no longer opens a `file:` address. It gets the page from a
Kestrel server that lives for one conversion, on `127.0.0.1` under a one-time path, and uses that same
server as its proxy. The server answers with the page and its static assets, and refuses everything
else: another host, `CONNECT`, a data file, a path or a link out of the page's folder.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Assistant/Tools/HtmlPageServer.cs`,
  `tests/Enigma.WorkTracker.Assistant.UnitTests/Tools/HtmlPageServerTests.cs`
- Modified: `src/Enigma.WorkTracker.Assistant/Tools/HtmlToPdfConverter.cs`,
  `src/Enigma.WorkTracker.Assistant/Mcp/WorkTrackerMcpTools.cs` (description of `save_pdf`),
  `tests/Enigma.WorkTracker.Assistant.UnitTests/Tools/HeadlessBrowserPdfConverterTests.cs`
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/CODE-REVIEW-6203.md`

## Deviations & follow-ups

- **Not run here: the real browser.** The build machine has no Edge, Chrome or Chromium, so nobody has
  yet seen a PDF printed through this server. Run `ARealBrowser_MakesAPdf` and
  `ARealBrowser_ReachesNeitherAFileNorAServer` with `WORKTRACKER_TEST_BROWSER=1` before a release.
- The plan resolved links and checked their target; the server refuses any link below the page's folder
  instead, which needs no second check.
- Added beyond the plan: the page is declared as UTF-8 when its bytes are valid UTF-8. Over HTTP a
  browser does not guess it as it does for a local file, and accents would have been garbled.
- The page's own scripts still run (charts), but may not connect anywhere.
- The system prompt already asks for a page without external resources: unchanged.

## Build/test evidence

- **Run baseline** (run branch, before the first dev): `dotnet build Enigma.WorkTracker.slnx` 0 warnings,
  0 errors; `dotnet test --solution Enigma.WorkTracker.slnx` 917 total, 835 passed, 80 skipped, 2 failed:
  `ClaudeCliLocatorTests.Path_IsSearchedInOrder` and
  `ClaudeCliLocatorTests.ConfiguredPath_ThatDoesNotExist_FallsBackToPath` (fixed by `CODE-REVIEW-B737`).
- This dev: 0 warnings, 0 errors, no `AVLN` line; 939 total, 856 passed, 81 skipped, the same 2 failed.
- 22 tests added, one of them the opt-in browser test. `CONNECT` and absolute-form requests for another
  host are sent over a raw socket and get 403.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Name of the WebRTC switch | `--force-webrtc-ip-handling-policy` | Read in Chromium's `content_switches.cc` | Trusting memory |
| Page read once or per request? | Once, into memory | The bytes checked for UTF-8 are the bytes served | Streaming the file |
