# Separator content-sizing validation

This standalone candidate is based on published Style commit `24b1802f0ed4fe0dafb6618c207957b6d4f377e4`. It changes only the default horizontal separator's intrinsic width from the finite offered constraint to zero. Templates retain the original base measurement path, and default stretch/line rendering remain intact. No public API, orientation or style feature is added. The four future Menu pixel tests were held outside compilation; this feature's Skia closure contains the published 153 tests plus one sizing regression.

## Controlled defect and correction

The genuine owned-popup test uses ordinary content-sized headers and no explicit row/popup width. The unchanged product produced width **1280** with the separator and **152.28125** without it; its standalone offered-120 separator desired width was120. The fixed product produces **152.28125** in both cases, desired separator size **0×1**, and arranged separator width **152.28125**. The actual header ContentPresenter remains content-sized at120.28125 pixels. Before geometry, after geometry, before PNG and after PNG preserve the real visual tree and software-Skia surfaces.

The **identical test DLL** is `de71f3ff87eab4cef3ef32bc14de63059168afbb5ca094be6bf071730d943489` before and after (byte comparison passed). Unchanged Framework DLL `d598fd0d2141bea33d95dfe046ad589d8e2e0352de5dcac0c9ad4f472152d128` becomes `9db172dfecec3a7c44850a999870341d4c07684d3bb9b5ee24fb712fac56a8ec`. The selected managed DLL comparison changes only Framework. Across the normalized117-file runtime selection, its XML documentation is the only additional byte change. The unchanged negative replay fails1/1; the fixed replay passes1/1. This is a preexisting product defect repair, not an arrow-rendering change or full Microsoft theme parity claim.

## Final gates

| Gate | Actual result |
| --- | --- |
| Current product and full Presentation test build | Strict zero warnings/errors |
| Full Presentation suite, including default stretch, explicit width and template coverage | 1142 passed, zero failed/skipped |
| Same Skia fixture build | Strict zero warnings/errors |
| Full standalone Skia suite | 154 passed, zero failed/skipped |
| Actual current XAML compiler | Strict zero warnings/errors |
| Same two canonical XAML/C# files through actual source-SDK Portable and WindowsWpf Page targets | Portable and WindowsWpf, both strict zero warnings/errors |
| Actual generated portable page and independent popup surfaces | Pass: width152.28125 with/without separator, desired0×1, arranged152.28125×1, all hosts closed |
| Root independent same-fixture replay | Pass with before/after750-source and117-runtime guards |

The source-SDK fixture explicitly imports the actual local SDK targets and removes package references in favor of fresh local products. The same shared source compiles against genuine Microsoft WPF references/BAML generation, but Microsoft WPF is not executed. This establishes source-SDK Page behavior and actual portable execution; it is not a packaged SDK-only migration result. Generated page hashes and both-backend identities pin the outputs. [Fixture instructions](../../../validation/SeparatorGeometry/README.md) describe the local wiring.

## Guard scope and chronological setup evidence

The final750-file compile-input guard passes after all gates. The original recorded runtime selection covers117 executable/resource/config/native files; it omits PDB and hidden coverage-map metadata. A later expanded recursive inventory covers **125 Skia**, **120 Presentation** and **34 SDK-host** files, including those metadata files. Full154/1142 suites and the generated SDK page reran once under those expanded guards; all hashes passed afterward. No product/test source changed for that expanded check. Root's independent117-file receipt retains its original scope.

The initial194-file snapshot included stale in-output reports and copied unused native assets. It and its successful hash check remain preserved. Normalization proof verifies exact retained115 nonnative files and the same two required Linux native bytes;77 unused files were removed (3 stale reports and74 unused native assets, including foreign-RID and inactive coverage assets). The controlled unchanged negative reran after normalization. The combined117-file selection was assembled from those unchanged components after that replay; it is not relabeled as the initial snapshot.

One initial fixed replay and root attempt failed before rasterization because MSBuild stale-file cleanup removed native links installed before a build. Both failures are preserved. The final links were formed after the relevant final builds and their immutable NuGet target bytes checked before/after execution; no product source changed to correct that setup failure. Final passing worker/root receipts are separate. Earlier source-development build errors also remain raw evidence; only the specifically named final builds above are claimed zero-warning/error gates.

The native link ledger, target hashes, original/final source and runtime manifests, raw logs, TRX archives and independent root receipts are preserved. Archive mapping records byte-preserving `.trx.txt` and `.sh.txt` names. HTML reports are omitted. Replay uses the stable fresh output paths in commands; all results are written outside guarded runtime roots.

These are Linux .NET10 software-Skia observations with deterministic desktop geometry and actual owned managed windows. They do not establish physical input, native Windows/macOS hosting, accessibility, complete WPF theme/API coverage, Microsoft pixels or performance improvement. Existing Menu/Header inventory status and earlier immutable stages remain unchanged.

Large complete-suite JSON and TRX receipts are losslessly archived as gzip/base64 `.txt` files. archives.json records original and archive lengths and SHA-256 values. Restore their exact original paths into a new directory with `ImportDirectoryBuildProps=false ImportDirectoryBuildTargets=false dotnet run --file RestoreEvidence.cs -- <this-validation-directory> <new-output-directory>`. The C# helper verifies both archive and restored bytes. This storage representation preserves the original test results and raw observations.
