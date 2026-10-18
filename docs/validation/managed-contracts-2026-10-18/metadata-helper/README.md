# Source-only explicit metadata profiles

Prepared for root review and execution only. No managed program, build, test, authored script, syntax check, Git operation, or live source modification was executed by this preparation agent. No metadata equality or Windows behavior result is asserted.

`FullMetadata.cs` is copied from the recovered v2251 extractor. Only an explicit new `extract-profile` dispatch and resolver branch were added. The existing `extract` mode retains its exact eight-assembly requirement including `RPF.WindowsBase`; it has not been weakened. The full extraction expressions, raw attributes, nullability, visibility rules, ordering, provenance wrapper, comparator, and mutation controls are unchanged. There is no member selection, annotation filtering, normalization, synthetic assembly, or legacy shim.

The new CLI is:

```text
extract-profile <profile> <manifest.tsv> <manifest-sha256> <assembly-path> <full-type-name>
compare <reference.json> <candidate.json>
```

Profiles require a caller-supplied lowercase SHA-256 for the complete manifest and verify every listed DLL before opening the metadata context. The extraction target must belong to the primary inventory. Resolution uses only those verified physical DLL paths; primary DLLs precede same-named core facades. Environment variables and unlisted sibling assemblies supply no fallback in this mode.

| Explicit profile | Primary DLLs | Core reference DLLs | Manifest SHA-256 |
| --- | ---: | ---: | --- |
| actual-main-v3164 | 10 | 167 | `0a3634004ce637d884ba1cba1e9ee929b19e91c4b176e99b934819c80e098d0a` |
| genuine-reference-v3164 | 50 | 167 | `74a8b86dea27e199b0a5b8785c82eb269821cba5c5efb25bf560b3e87bc3cae3` |
| genuine-runtime4-v3164 | 4 | 167 | `41b6d098d21813d4e717e49d7f832264e6b176ae72b1b684f46b122b13290bea` |

The candidate manifest pins the actual main artifacts at `/tmp/family-main-artifacts-v2772/bin/RPF.Presentation.Tests/release_net10.0`: six own assemblies (`RPF.Core`, `System.Xaml`, `WindowsBase`, `System.Windows.Input.Manipulations`, `PresentationCore`, `PresentationFramework`), `AngleSharp`, `ReactiveUI.Primitives`, `ReactiveUI.Primitives.Core`, and `ReactiveUI.Disposables`. A later root-selected actor with different bytes requires a new reviewed manifest and SHA; there is no automatic refresh.

The genuine reference profile lists all desktop 10.0.13 reference DLLs and all core 10.0.13 reference DLLs. The genuine runtime profile lists exactly the four genuine DLLs already present in `/tmp/genuine-wpf-runtime-v2169` plus the same complete pinned core references. Its physical directory must contain exactly those four DLLs; the existing package is not used as a resolver fallback. These seven targets are public `PresentationCore`/`PresentationFramework` types. Their internal manipulation signatures are excluded by the unchanged public/protected visibility rule; no public manipulation DLL is invented for the runtime-four profile.

`types.tsv` supplies all seven complete type names. `run-extractions.sh` is unexecuted source for root review: after root builds the project, it extracts all 21 complete contracts and runs all 14 actual-reference/actual-runtime comparisons, retaining comparator output and exit status separately. Unequal contracts are retained as negative evidence. A compare exit status alone is not a parity claim; root must review its JSON and any execution error. All raw captures retain source path, file SHA-256 and MVID.

Suggested root commands, not executed here:

```sh
dotnet build /workspace/scratch/direct-main-metadata-profile-v3164/DirectMainMetadataProfile.csproj -c Release
bash /workspace/scratch/direct-main-metadata-profile-v3164/run-extractions.sh /workspace/scratch/direct-main-metadata-profile-v3164/bin/Release/net11.0/DirectMainMetadataProfile.dll /workspace/scratch/direct-main-metadata-profile-v3164/root-results
```

All genuine packages identify version 10.0.13 and MIT licensing. `provenance/` retains their license and nuspec text, package-file hashes, and the original extractor SHA. The package repository identity is recorded by the original nuspec files; this source preparation does not independently validate package signatures or claim a new authenticity seal. Root alone selects the final actor, builds, executes controls, and records acceptance.
