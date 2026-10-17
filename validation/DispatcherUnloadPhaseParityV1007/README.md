# Dispatcher pending-unload phase coverage scope

`coverage-scope.json` selects the two newly executable subscription/removal lines
in `FrameworkElement.Lifecycle.cs` for the final v1007 actor. The range includes
non-executable context, which does not enter the denominator. The root's retained
receipt reports 2/2 lines covered, with zero branches (N/A).

The root ran fourteen `DispatcherWindowLifetimeTests`, seven
`PendingUnloadShutdownTests`, and the single Media3D culture-formatting regression
on .NET 10.0.13 Linux through bounded children. Each child exited 0 without timeout.
The final actor's six-module identity proof verified all 1,001 retained PDB source
documents, and frozen runner hashes passed after execution.

The [retained dossier](../../docs/validation/dispatcher-unload-phase-2026-10-17/README.md)
contains exact raw receipts, reports, tool and test sources, source proof and
identity hashes. Its archive excludes binaries. Strict .NET 8/9/11 product builds and the .NET 10 presentation test build pass
with zero warnings/errors for the updated
actor. Exact logs are retained there. Broad admission remains pending; the rejected
overlapping pre-fix broad batch is not a clean pass.
