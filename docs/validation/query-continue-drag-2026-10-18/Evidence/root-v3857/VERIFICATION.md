# QueryContinueDrag root verification receipt

Decision: **BOUNDED ACCEPTED** for the passive managed `QueryContinueDragEventArgs` carrier, `QueryContinueDragEventHandler`, localized invalid-action validation, and direct typed dispatch.

- `RPF.PresentationCore` strict Release owner builds passed on `net8.0`, `net9.0`, `net10.0`, and `net11.0`.
- The isolated strict fixture built with zero warnings and errors and passed 6/6 tests with no failures or skips.
- Whole-file changed-code coverage passed at 17/17 lines and 6/6 branches for the payload, 3/3 lines and 0/0 branches for the resource helper, and 20/20 lines plus 6/6 branches in aggregate. Both coherent file-removal controls failed their gates.
- Official WPF 10.0.13 REF/runtime and all four owner/package candidates passed the selected raw metadata and symbolic IL comparisons.
- The final normal package contains four primary DLL/XML pairs, 13 satellites per target, the exact live package README, one guide link, one dossier link, and no test or validation payload.
- The full `RPF.Presentation.Tests` project remains blocked by unrelated `RoutedCommandTests.cs` analyzer drift from upstream commit `f14c3a52`; the corrected QueryContinueDrag test itself builds and passes in isolation.

This acceptance does not claim a drag producer or loop, native/OLE input, Windows execution, per-TFM no-load extraction of every compiled resource value, the broad project matrix, or the planned full mutation suite.
