# Stylus point property actual results

## Builds and tests

| Operation | Exit | Warnings/errors | Elapsed | Result |
| --- | ---: | --- | ---: | --- |
| Current `PresentationCore` `net8.0` strict build | 0 | 0 / 0 | 33.311 s | pass |
| Current `PresentationCore` `net9.0` strict build | 0 | 0 / 0 | 39.475 s | pass |
| Current focused fixture/`PresentationCore` `net10.0` strict build | 0 | 0 / 0 | 80.180 s | pass |
| Current `PresentationCore` `net11.0` strict build | 0 | 0 / 0 | 36.346 s | pass |
| Focused TUnit execution with coverage | 0 | — | 4.524 s | 21/21 pass |

The first current fixture attempt failed before compilation because `dotnet` was absent from the child process `PATH`; the corrected bounded run pins the toolchain and passes. A four-way isolated attempt first failed because new artifact roots had no restored assets. Its corrected parallel rerun restored successfully but all four workers timed out after 180 seconds under CPU contention before `PresentationCore` completed. Sequential warmed builds then passed. All failed attempts remain retained.

## Metadata comparisons

| Type | Genuine runtime | Genuine REF |
| --- | --- | --- |
| `StylusPointProperty` | raw exact | raw exact |
| `StylusPointProperties` | raw exact | raw exact |
| `StylusPointPropertyInfo` | raw exact | raw different only at `Resolution` write nullability (`Unknown` in REF, `NotNull` in candidate) |

Every extraction and runtime comparison completed without timeout. The REF inequality is the authentic internal-setter shape, not a behavior failure.

## Coverage

The scoped coverage gate passes at 100%: 240/240 executable lines and 156/156 branches. Per-file numerators and denominators are recorded in the dossier README and the retained JSON receipts.
