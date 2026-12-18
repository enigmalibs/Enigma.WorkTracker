# FEATURE-1AE3-PHASE02 — Exchange file and export service

## Summary

Core gains `Enigma.WorkTracker.Core.Exchange`: the export file format (one JSON document — `format`,
`formatVersion`, `appVersion` and four flat lists of the domain records), a validator that checks
exchanged data against the services' rules and a closed tree, and `WorkspaceExchangeService`, which
reads the whole workspace in canonical order, writes an export atomically (temporary file, then move)
and reads an export back, refusing every invalid file with an `ExchangeFileException` naming it. The
follow-up year limits moved to `DomainRules` so the validator and `FollowUpService` share them. The
service is registered in `AddWorkTrackerCore`.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Exchange/WorkspaceData.cs`, `ExchangeFormat.cs`,
  `ExchangeDocument.cs`, `ExchangeFileException.cs`, `ExchangeValidator.cs`, `ImportFile.cs`,
  `WorkspaceExchangeService.cs`
- Created: `tests/Enigma.WorkTracker.Core.UnitTests/Exchange/SampleWorkspace.cs`,
  `ExchangeValidatorTests.cs`, `WorkspaceExchangeServiceTests.cs`
- Modified: `src/Enigma.WorkTracker.Core/Services/DomainRules.cs`, `Services/FollowUpService.cs`,
  `ServiceCollectionExtensions.cs`
- Modified: `tests/Enigma.WorkTracker.Core.UnitTests/ServiceCollectionExtensionsTests.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-1AE3.md`

## Deviations & follow-ups

- None from the plan.
- A whitespace-only name, title or description counts as blank in the validator (the services trim or
  blank them the same way), so `"   "` as a name gives "the name is required.".
- No test writes a file over `MaxFileBytes` (256 MiB): the check is two lines and the plan does not
  list it among the tested refusals.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Message for a JSON `null` document | `is not a valid export: it holds no document.` | The plan gives the prefix only; this names what is wrong |
| `Validate(null)` | Read as empty data (no throw) | The plan says it never throws; `ExportAsync` and `ReadFileAsync` guard their own arguments |
| Validator test layout | One theory, a case name per row and message of the plan's table | Every message is checked exactly, one error per case |
| Extra tests | Replacing an existing file, a cancelled export writing nothing, missing lists, the "(and N more)" tail, the lock wait | Each covers a branch the plan describes but does not list |

## Build/test evidence

- Baseline: the run's, recorded in `docs/done/FEATURE-1AE3-PHASE01.md` (clean: 0 warnings, 0 failures).
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings / 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 808 total, 732 passed, 76 skipped, 0 failed.
- Fix cycles: 1 — the first run failed one new test (`Export_ReplacesAnExistingFile` expected 10 items;
  the sample has 11); the test now compares the read data with the sample.
- Tests added (69): `ExchangeValidatorTests` (the sample and empty data valid, 38 rule cases, every
  error listed), `WorkspaceExchangeServiceTests` (round trip field for field; envelope, enums by name
  and `été` unescaped; byte-identical files whatever the order given; subset; unclosed selection and
  missing folder leave no file or `.tmp`; 13 refusals of `ReadFileAsync` with their messages;
  `ExistingIds` by kind; `ReadWorkspaceAsync` canonical, archived included, orphans left out; the lock
  wait), and the DI resolution in `ServiceCollectionExtensionsTests`.
- Documentation sweep: nothing user-facing changed yet (no UI); the README describes the feature in
  PHASE06, as planned.
