# CODE-REVIEW-6203 — [High] PDF tool reads files and network

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-6203-one-time-page-server`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SEC-01`, severity High, of `docs/review/2026-12-29-solution.md`.

## Objective

Printing assistant-written HTML to PDF can no longer read a local file outside the page's own
assets, nor reach the network.

## Finding

**The PDF tool renders assistant-written HTML with full `file://` and network access**

**Locations**
- `src/Enigma.WorkTracker.Assistant/Tools/HtmlToPdfConverter.cs:83-94`
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantFileToolService.cs:61-64`
- `src/Enigma.WorkTracker.Assistant/Tools/AssistantFileToolService.cs:94-109`

**Why it matters** — in "app folder" mode the assistant may read neither `settings.json` (`Cli/ClaudeCliArguments.cs:46`) nor anything outside the Work Tracker folder, and has no network tool. The PDF tool checks only where the HTML and the PDF live, then opens the HTML in a headless browser from a `file://` URL with no restriction. Nothing stops a page that frames `file:///…/settings.json` (the API key and the database password, clear text off Windows — SEC-02) or any other file the account can read, prints it to a PDF in the files folder and has the assistant read that PDF back; a remote image URL then carries the data out. Text in a note or an imported workspace can steer the assistant into exactly that. Read from the code, not exercised: no browser was run in this review.

**Recommended fix** — stop loading from `file://`: serve the HTML from the in-process loopback server on a one-time URL (an `http` origin cannot load `file:` resources) and start the browser with every non-loopback request blocked (`--host-resolver-rules`, or a dead `--proxy-server`). Cover both in the `BuildArguments` tests and in the browser test.

**Rule** — review-standards `reference/security.md` §Paths and files, §Injection.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- The printing code is `HeadlessBrowserPdfConverter` (`Tools/HtmlToPdfConverter.cs`);
  `AssistantFileToolService` decides which HTML and PDF paths are allowed and stays the gate for
  them.
- The Assistant project already references `Microsoft.AspNetCore.App`: a second small Kestrel
  endpoint costs no dependency.
- The build machine has no Edge, Chrome or Chromium: the browser test cannot run here. What can be
  checked is the page server (over `HttpClient`) and the command line.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `Tools/HtmlPageServer.cs` (internal, `IAsyncDisposable`): Kestrel on `127.0.0.1`, random port,
   alive for one conversion. It answers `GET`/`HEAD` on `/<random token>/<file name>` with the HTML
   and, under the same token, static assets (style sheets, scripts, images, fonts) found in the
   HTML's folder. Every other request, whatever its host or method, gets 403.
2. Assets: extension allow-list (never `.json`, `.db`, `.html`), path resolved and kept under the
   HTML's folder, links resolved to their final target and checked again.
3. Every response carries a `Content-Security-Policy` that forbids frames, objects, forms and
   connections, and allows inline style and script, `data:` and the page's own origin.
4. `BuildArguments` takes the page URL instead of the path and routes the whole browser through that
   server: `--proxy-server` on the loopback port with `--proxy-bypass-list=<-loopback>` (so loopback
   requests go through it too), `--host-resolver-rules=MAP * ~NOTFOUND , EXCLUDE 127.0.0.1`, and the
   WebRTC policy that forbids non-proxied UDP.
5. Update the tool description and the system prompt where they speak of external resources; keep
   the timeout message true.
6. Tests: the server (page served, asset served, traversal, other extension, link out of the folder,
   wrong token, foreign host in absolute form, `CONNECT`), the arguments, and the opt-in browser
   test extended with a page that frames a local file and loads a remote image.

## Acceptance criteria

- No `file:` URL reaches the browser's command line.
- A request for anything but the page and its allowed assets is refused, shown by tests that run
  without a browser.
- The existing converter and file-tool tests pass, adapted only where the argument changed.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Serving PDFs or HTML to anything but the converter's own browser.
- Restricting `Unlimited` file access, which the user opts into.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Block the network how? | The one-time server is also the browser's proxy, with resolver rules on top | Every request then passes one place that refuses by default, HTTPS included | Resolver rules alone (IP literals and prefetches are doubtful); a dead proxy (would block the page itself) |
| Reuse the MCP server? | No, a separate server per conversion | The MCP server holds the data tools and a long-lived token; a page must never share its origin | A route on `WorkTrackerMcpServer` |
| Assets beside the HTML? | Served, by extension allow-list | Pages with a local style sheet or image worked before and should still | HTML only (breaks them); the whole folder (would serve `settings.json`) |
