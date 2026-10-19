# CollectionViewRegisteringEventArgs exact-current validation

## Decision and scope

The passive `System.Windows.Data.CollectionViewRegisteringEventArgs` contract and its documentation are **bounded accepted and integrated on exact commit `104471a88324f08abba0d936b377c22c40a38dcb`**. The four technical files—product source, repository test, focused project, and coverage settings—are byte-identical to the exact-`b7d53933082c95a1d3bded0bfaf7d0617aa49d05` technical packet. A fresh successor review rebased the documentation and navigation onto `cb104c24`; the later `cb104c24..62c542cc` interval has no overlap with any overlay path or direct compile prerequisite. Root then composed the packet on `104471a8`; that interval changes no technical path or compile prerequisite, and its three navigation overlaps were merged to preserve both cohorts.

The implementation is a public unsealed `EventArgs` subclass with one internal `CollectionView` constructor, one mutable private field, and one public getter. Construction stores the supplied reference unchanged, including null. RPF does not expose `BindingOperations.CollectionViewRegistering` and has no other producer. This cohort adds no registration event, callback, collection-view engine behavior, thread synchronization, native/platform behavior, or Windows execution result.

The `b7..62c542cc` interval overlaps only `README.md` and `docs/consumer/README.md` in the original 11-path packet. Their exact-current merges retain the XamlSourceInfo, GestureRecognitionResult, DataFormat, and GeometryHitTestResult navigation. The carrier guide, live Markdown parity worklist, consumer index, root index, focused-validation README, and package-specific `RPF.PresentationFramework` README were reviewed together. Frozen machine-readable worklists remain unchanged.

## Authorities and provenance

The independently reviewed input packet contains 55 regular files, 54 self-excluding seal entries, no symbolic links, and passes every SHA-256 check. Its `PACKET.sha256` hash is `b13c067c2970fe539d6502a134a0d63eb47fcbd88aa69ea2557d83fadb32ff7e`. The exact-b7 technical successor packet also passes its 11-path domain, payload-hash, manifest, and deterministic-archive replay.

The public declaration authority is Microsoft.WindowsDesktop.App.Ref 10.0.13 `PresentationFramework.dll` (`bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`). The runtime authority is the `win-x64` Microsoft.WindowsDesktop.App runtime 10.0.13 assembly (`c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019`) extracted from the genuine package (`af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`). The canonical source copy has SHA-256 `11ae994ed1cd3ff70b0a4bf3d9c079ed50ba7d7896fd34d8deca744b20c54d45` and was exercised separately with exit code 0. The successor review independently reproduced all five hashes rather than relying only on the retained summaries.

## Results

| Gate | Result |
| --- | --- |
| Exact-b7 owner Release builds | .NET 8, 9, 10, and 11 passed with 0 warnings and 0 errors |
| Exact-b7 focused Release builds | .NET 8, 9, 10, and 11 passed with 0 warnings and 0 errors |
| Exact-b7 focused execution | 3/3 passed on each target; 12/12 total, no failures or skips |
| Exact-cb104c24 successor replay | Restore, four strict owner builds, four focused builds, and 3/3 focused executions on each of .NET 8, 9, 10, and 11 passed |
| Exact-62c542cc admission | `cb104c24..62c542cc` changes 19 unrelated SCTK documentation, validation, and Rust paths; all 13 overlay paths and direct compile prerequisites are unchanged |
| Exact-104471a8 root integration | No technical or compile-prerequisite overlap; three navigation files were merged with the attached-property cohort |
| Root focused replay | Strict `net10.0` focused build passed with zero warnings/errors; 3/3 tests passed |
| Whole new production-file coverage | Exact-b7 record: 4/4 executable lines, 100%; no executable branch denominator; 98% gate passed. The unchanged file is measured again in the exact-cb104c24 replay |
| Public metadata | 4/4 source assemblies and 4/4 package assemblies exactly matched the official reference rows |
| Runtime metadata and normalized IL | 4/4 source assemblies and 4/4 package assemblies exactly matched the official runtime contract |
| Callers | Source 4/4, official-reference-to-candidate 4/4, extracted-package 4/4; every run returned 0 |
| Normal package | Repository-supported serialized pack exited 0 and produced all four `lib` assets |
| Package bytes | Every extracted `PresentationFramework.dll` was byte-identical to the corresponding owner output from the supported pack |
| Documentation | Seven changed Markdown files, 757 repository link targets, seven fragment references, case, normalized-path containment, and `git diff --check` passed |

The public contract digest is `ee4729abba23690dad935aff5601f29953b629ea7c10648373affde388568529`. The runtime metadata/normalized-IL digest is `301b2eafd9dfc5beae7bccaf233a826776750c8ad1b7738af95ad24456f5bd59`. The retained four-target package is `RPF.PresentationFramework.0.1.0-preview.0.3964.nupkg`, SHA-256 `4febbf05cd6e960d474e7795ac9b213412cb301f5fa17a70ef848ff17f448551`.

## Corrected validation fixtures

The first external source-caller build exposed a conflict between the .NET `WindowsBase` facade and RPF's canonical WPF identity. Importing the repository runtime-identity repair target corrected the fixture; all four corrected callers then built with zero warnings/errors and returned 0. An intermediate run also showed why the dependency-file repair hook is required. These were caller-fixture failures, not product failures, and the original receipts remain retained.

Two rejected pack commands are retained as command-fixture receipts. The first passed a semicolon list through the CLI incorrectly. The second propagated `TargetFrameworks` globally to referenced projects. The accepted command follows `tools/Build.cs`: `src/Directory.Build.props` supplies the target frameworks, and `dotnet pack` runs serially with the version override. It exited 0 without a product or project-file waiver.

The exact-`cb104c24` replay initially omitted `RPF.slnx` and `schema/control-layout.cs.template` from its sparse checkout. That attempt failed before evaluating the carrier. Restoring those tracked build inputs produced the accepted replay without a source or project change; the pre-product fixture failure is retained separately from the passing gates.

## Evidence boundary

The retained technical packet includes strict build logs, TRX results, raw Cobertura plus the parsed gate, metadata and IL comparison results, caller compile/run receipts, package inventory and hashes, exact path domains, and replay verification. The successor adds a separate documentation review, interval/overlap audit, link and path validation, and strict four-target compile/execution replay on exact `cb104c24`; unchanged overlay preimages and compile prerequisites admit those results on exact `62c542cc`. It does not claim a broad existing test-suite run, a new exact-current package replay, Windows runtime execution, event production, or broader binding-engine acceptance.
