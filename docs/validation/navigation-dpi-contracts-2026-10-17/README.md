# Navigation and DPI bounded contract acceptance — 2026-10-17

The six fixtures accept 13 public types against genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 declared public/protected metadata, with raw and semantic equality including nullable encodings. Official-reference-compiled callers execute against physical candidate assemblies on .NET 10.0.13 with roll-forward disabled. Genuine reference assemblies supply metadata and compilation contracts; Windows WPF runtime behavior was not replayed.

| Fixture | Focused tests | Executable lines | Branches |
| --- | --- | --- | --- |
| [FragmentNavigationEventArgsParityV1478](../../../validation/FragmentNavigationEventArgsParityV1478/README.md) | 6/6 | 8/8 | 0/0 (N/A) |
| [NavigationProgressEventArgsParityV1479](../../../validation/NavigationProgressEventArgsParityV1479/README.md) | 6/6 | 10/10 | 0/0 (N/A) |
| [NavigationEventArgsParityV1480](../../../validation/NavigationEventArgsParityV1480/README.md) | 6/6 | 16/16 | 4/4 |
| [NavigationFailedEventArgsParityV1481](../../../validation/NavigationFailedEventArgsParityV1481/README.md) | 6/6 | 16/16 | 0/0 (N/A) |
| [DpiScaleParityV1482](../../../validation/DpiScaleParityV1482/README.md) | 7/7 | 9/9 | 2/2 |
| [DpiChangedEventArgsParityV1483](../../../validation/DpiChangedEventArgsParityV1483/README.md) | 6/6 | 7/7 | 0/0 (N/A) |

All six callers passed; focused runs have zero failures and zero skips. Every reported line denominator is fully covered and exceeds the 98% threshold. Declaration-only delegates have no executable coverage denominator. Navigation coverage also includes the two existing WebBrowser producer helpers; final DPI coverage includes the whole argument source and the complete DpiEventFactory expression at schema/browser-core-api.cs.template line 53.

The initial strict framework build (framework-fifth.log) completed with zero warnings/errors in 64.57 seconds. The final DPI strict framework build (framework-seventh.log, retained under results/initial) completed with zero warnings/errors in 72.04 seconds. Both source identity reviews passed for six physical modules and 1,085 PDB source documents; the final review identifies the frozen v1527 actor and sources.

## Metadata mutation controls

| Type | Rejected leaf mutations |
| --- | --- |
| FragmentNavigationEventArgs | 186 |
| FragmentNavigationEventHandler | 159 |
| NavigationProgressEventArgs | 172 |
| NavigationProgressEventHandler | 159 |
| NavigationEventArgs | 256 |
| NavigatedEventHandler | 159 |
| LoadCompletedEventHandler | 159 |
| NavigationStoppedEventHandler | 159 |
| NavigationFailedEventArgs | 354 |
| NavigationFailedEventHandler | 159 |
| DpiScale | 243 |
| DpiChangedEventArgs | 88 |
| DpiChangedEventHandler | 159 |

The initial DpiChangedEventArgs comparison failed and is retained as history. The final comparison supersedes it: explicit getter-only properties backed by private readonly fields match genuine reference accessor metadata. Canonical runtime source uses private-set auto-properties; equality of that private runtime implementation is not claimed.

## Retained evidence

[evidence.tar.gz](evidence.tar.gz) and [SHA256SUMS](SHA256SUMS) retain the root-sealed dossier. The archive separates results/initial (all v1498 history) from results/dpi-final (all v1527 history), with corresponding sources/initial and sources/dpi-final, the six final fixture sources, and tool/source hashes. The historical absolute paths in receipts describe the execution workspace; use the retained archive copies for review.

Initial results supply the 11 accepted types other than DpiChangedEventArgs and DpiChangedEventHandler. Final DPI results supply those two accepted comparisons, caller-launcher, focused-third-launcher, coverage-third.cobertura.xml, whole-source-coverage.json, and final source identity receipts. Do not substitute the initial failing DPI comparison or earlier coverage reports for final evidence.

The first final-DPI coverage attempt used a bad relative settings path. The second passed all six tests but stale instrumented DLLs prevented usable source coverage. Original DLL hashes were verified after restoration before the third launch; the third passed six tests and covered 7/7 lines with zero branches. Both earlier attempts remain in history as coverage collection problems, not contract test failures.

Acceptance covers the event data, typed delegates, value contract, two browser producer helpers, and DPI factory behavior described in the fixtures. It does not accept the existing navigation engine as a whole, a complete navigation pipeline, Window/monitor DPI integration, automatic DPI propagation, layout/rendering/text integration, all target frameworks, or Windows WPF runtime replay.
