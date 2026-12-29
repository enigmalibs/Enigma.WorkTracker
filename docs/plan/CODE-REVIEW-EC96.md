# CODE-REVIEW-EC96 — [High] No last-resort error handler

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-ec96-last-resort-handlers`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `EXC-01`, severity High, of `docs/review/2026-12-29-solution.md`.

## Objective

An exception nobody caught is logged with its stack trace and shown, and ends the application only
when its state cannot be trusted.

## Finding

**No last-resort exception handler: an unexpected failure in a command ends the app without a log entry**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Program.cs:24-31`
- `src/Enigma.WorkTracker.Desktop/App.axaml.cs:53-62`
- `src/Enigma.WorkTracker.Desktop/ViewModels/MainWindowViewModel.cs:30`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:44`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs:36`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/SettingsPageViewModel.cs:21`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs:197`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs:153`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs:162`

**Why it matters** — none of `AppDomain.CurrentDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException` and `Dispatcher.UIThread.UnhandledException` is registered. `AsyncRelayCommand` rethrows a faulted handler's exception on the UI context, so any exception a handler does not catch closes the application, and the log file gets no line about it. The listed handlers have no `try`, or one for `StorageException` only; the filtered catches in `Services/WorkspaceEditor.cs`, `Services/WorkspaceExchanger.cs` and the topic ViewModels name three exception types and rely on the same missing net. A platform file dialog that throws is enough.

**Recommended fix** — register the three handlers in `App.OnFrameworkInitializationCompleted`, right after the host is built: log at `Critical` with the exception, show the error once through `IUserFeedback`, mark the dispatcher exception handled when the state is known to be good and exit otherwise. Keep the typed catches as they are.

**Rule** — review-standards `reference/exceptions.md` §Global handlers, §UI command handlers.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `AsyncRelayCommand` rethrows a faulted handler's exception on the UI context, where
  `Dispatcher.UIThread.UnhandledException` sees it.
- `UserFeedback.Error` logs and shows; it needs the dialog and info-bar hosts, registered in
  `App.OnFrameworkInitializationCompleted`.
- The log is Serilog's file sink, disposed with the host.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. `Services/UnhandledExceptionHandler` (singleton): `Attach()` registers
   `Dispatcher.UIThread.UnhandledException`, `TaskScheduler.UnobservedTaskException` and
   `AppDomain.CurrentDomain.UnhandledException`; `Detach()` at exit.
2. All three log at `Critical` with the exception. A dispatcher exception is shown and marked
   handled once the shell is up; before that, and for an exception that leaves the process
   unreliable (`OutOfMemoryException`, `AccessViolationException`), it is left unhandled. An
   unobserved task exception is logged, shown and marked observed. The app-domain handler logs and
   flushes: the process is ending.
3. Showing never throws back into the handler, and the same failure repeated in a burst is shown
   once.
4. `App` attaches it right after the host is built.
5. Unit tests over the decision (handled or not) and the logging, with a recording logger and
   feedback.

## Acceptance criteria

- A command handler that throws an unlisted exception leaves the application running, with one
  `[FTL]` line carrying the stack trace and one message on screen.
- An exception before the shell is up still ends the process, after a log line.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The typed catches already in place.
- A crash-report upload.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| When is a dispatcher exception survivable? | Once the shell is shown, except memory and access violations | Data is written atomically by the services, so a failed command leaves valid state | Always exit (loses a form being edited); always continue |
