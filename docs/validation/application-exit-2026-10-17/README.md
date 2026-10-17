# Application Exit integration — 2026-10-17

The frozen actor1627 passes the bounded `System.Windows.Application.Exit` event, add/remove accessors, protected virtual `OnExit(ExitEventArgs)`, and shutdown integration checks on Linux with actual .NET 10.0.13. Raw selected-member metadata matches official WPF 10.0.13; 12 focused tests and the genuine-reference-compiled caller pass. This accepts the selected Exit contract and exercised portable lifecycle paths. The [evidence archive](evidence.tar.gz) is independently extracted and verified against its [outer SHA-256 manifest](SHA256SUMS) and every inner file hash.

Consumer behavior and examples are in [Application Exit lifecycle](../../application-exit-lifecycle.md); the [public fixture](../../../validation/ApplicationExitLifecycleParityV1602/README.md) describes implementation and replay inputs.

## Accepted behavior and limits

Event registration, removal and protected raising enforce dispatcher ownership. Subscriber invocation retains sender/argument identity, multicast order, removal, null protected arguments and original exception identity. Derived overrides can invoke base or suppress notification; raising `OnExit` alone does not initiate shutdown.

Accepted shutdown commits its state before attempting all window closes, raises Exit once afterward, preserves the handler’s final exit code even if it throws, then attempts browser-registry cleanup. The first failure wins across window closing, Exit and browser cleanup. Repeated or reentrant shutdown does not overwrite the committed code or raise again. The focused checks include Run and external-session cleanup, live dispatcher state during Exit, retained singleton/MainWindow identity, and presenting-dialog rejection before shutdown commits.

These are actual portable runtime tests using published host/browser integration seams. They do not establish native window/browser-engine behavior, Microsoft Windows WPF runtime replay, whole-Application API or lifecycle parity, Startup/session-ending event integration, or operating-system shutdown notifications.

## Final receipts

| Gate | Retained result |
| --- | --- |
| Strict third framework closure build | 0 warnings, 0 errors; 51.63 seconds (`results/initial/framework-third.log`) |
| Raw metadata | `passed`, `rawEqual` and `semanticEqual` true; all 145 leaf mutations rejected (`results/final/Application-exit-comparison.json`) |
| Focused second execution | 12 passed, 0 failed, 0 skipped; child exit 0 (`results/final/focused-second-launcher`) |
| Whole changed-method coverage | 32/32 executable lines and 10/10 branches, both 100% (`results/final/whole-method-coverage-second.json`) |
| Genuine-reference caller | Official 10.0.13 reference compilation; candidate execution PASS, child exit 0 (`results/final/caller-launcher`) |
| PDB/source identity | Six paired producer modules, 1,111 source documents; all identities and source checksums verified (`results/final/pdb-review/identity-receipt.json`) |

Metadata is projected to Exit, add_Exit, remove_Exit and OnExit. The comparison tool’s generic “All declared public/protected metadata” label describes the selected projection, not every Application member. Nullable encodings remain part of the raw comparison.

Coverage selects complete source ranges 54–69 (event accessors), 269–306 (Shutdown(int)) and 437–442 (OnExit), including existing close-attempt and failure-precedence paths and both shutdown lambdas. The 98% gate uses executable source lines and reported branches within these ranges; whole-assembly runner percentages are unrelated. The scope journal records annotation-only exclusions, the absence of an explicit initializer on the new field, unchanged existing initializers, and source-identical helper bodies after precisely removing reference nullable annotations. This is a source-semantic audit, not a compiled IL comparison. Final Application.cs SHA-256 is `17b051f488e4dd589956c5bc2b7a26f2eb03463cd26bb7b44b332b4b40100201`.

The physical caller closure contains PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core and System.Xaml plus ReactiveUI.Primitives and AngleSharp. Closure checks print binary hashes and reject missing/fallback loads. Final PresentationFramework SHA-256 is `816cfb2aa0e1fbbe01055b2e44cfbe36264aef034c93bf37e6b761a3bbe11a7e`. Both successful launchers use the pinned dotnet executable SHA-256 `3502c571a71e45a540a21c62f0a7963c60f5ce34bb039fd9c3ba144d0fcf99e9`.

## Superseded attempts

The initial actor1602 selected-member comparison failed raw and semantic equality because member-level nullable adjustments left an enclosing nullable-context mismatch. The final source uses file-wide annotation alignment and removes reference-type nullable markers. This can change compiler-emitted nullable metadata outside the selected members; it provides no whole-Application metadata acceptance.

The first focused execution passed 11 of 12 tests; its failure was a missing transitive ReactiveUI.Primitives.Core fixture dependency. Adding the fixture PackageReference corrected the setup, and the second execution passed all 12. Initial failures and first coverage remain retained history. Counts are 12 unique tests, not the sum of both executions.

## Evidence retention and seal status

Original receipt locations are `/tmp/recovery-v1602-results` and `/tmp/recovery-v1627-results`; frozen sources are `/tmp/recovery-v1602-sources` and `/tmp/recovery-v1627-sources`. The source-scope review is `/workspace/scratch/application-exit-scope-v1624/scope-review.json`. Original absolute paths in receipts are provenance, not portable replay destinations.

The sealed [evidence archive](evidence.tar.gz) and [SHA256SUMS](SHA256SUMS) retain `results/initial` (actor1602), `results/final` (actor1627), `sources/initial`, `sources/final`, the public fixture, shared metadata source, tool sources and scope review under `fixture/`, and binary hash and retirement manifests under `proof/`. Final private fixture configuration is retained in `results/final/private-config`. Executable actor and tool binaries remain outside this archive.

Independent extraction verified every inner file hash, the live actor/tool binary pins, the retired harness archive's outer hash, and every retired runner/tool entry by streaming it from that verified retired archive. The extracted final Application source compares byte-for-byte with the accepted source. The extracted archive contains no DLL, PDB, signing key or raw profiling files. The seal procedure is retained locally at `/workspace/scratch/seal-application-exit-v1639.sh`; portable verification begins with `sha256sum -c SHA256SUMS` beside the archive, followed by extraction and verification of its inner `SHA256SUMS`. Original absolute binary paths in proof manifests document the verified local closure; they are not bundled replay binaries.
