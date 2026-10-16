# Six automation enum contracts

This change adds six complete `PresentationCore` enums and six exhaustive test rows. It changes no peer stub, Browser source, schema, generator, provider assembly, or existing runtime method. The pinned public WindowsDesktop reference is 10.0.13; it is read through `MetadataLoadContext` only. Microsoft implementation bodies and native runtime behavior are outside this evidence.

## Actual checks

- Unchanged physical `validation/AutomationEnums/Shared/Caller.cs`: genuine reference build 0 warnings/errors; actual SDK BEFORE build has exactly six CS0234 missing-enum diagnostics and no warnings. The healthy dispatcher control returns 31. The original genuine all-enum entry initially fails at the first missing type, `AutomationHeadingLevel`; this single runtime failure is not represented as six independent failures.
- Original genuine and freshly rebuilt actual SDK AFTER callers each run both entries successfully through the real private `WpfCompatibilityHost`: marker 31, numeric exit 0, actual private WindowsBase or PresentationCore owner and no observer errors. The SDK uses six pinned normal references, published compiler 25dc and both native-copy flags false. Core's retained historical implementation-as-reference input is disclosed.
- Normal PresentationCore build: 0 warnings/errors, 21.33 seconds. Original full affected PresentationFramework test actor: 0 warnings/errors, 63.46 seconds; the current test-source refresh is 0 warnings/errors, 74.09 seconds. Actual complete Csc input ledgers contain 447 and 508 files respectively; both reference resolutions report `NativeCopyLocalItems=[]`.
- Exact selected rich metadata matches all six canonical declarations with no normalization: owner, type/base/underlying-field flags, interfaces, literal names/values, typed attributes and effective value-type nullability.
- The scope-aware audit compares all existing own PresentationCore type/member projections, raw attributes, fields, locals, EH regions and decoded symbolic instructions with no maps, exclusions or body allowances. It finds zero changes across 322 types, 3,571 methods, 3,446 bodies, 1,308 fields, 969 properties and 36 events. Exactly six types are added. Ordered assembly/module references and recursively scoped signatures are included. This is the explicit projection implemented by the supplied tool, not raw PE/MVID/PDB equality or every CLI table.
- One combined run passes all **2,697** outcomes, with no skips and numeric exits 0: 641 WindowsBase, 1,881 PresentationFramework and 175 Skia. Every `UnitTestResult` and all counters are parsed. This composition includes the separately owned serializer-context candidate SX6df and its three new WB rows as well as these six enum rows; publication correspondence is recorded separately. It is not an enum-only published-main suite.

## Reproduce

The checked-in projects are `validation/AutomationEnums/{Genuine,SourceSdk,Metadata,BodyAudit}`. Genuine and SourceSdk link the same physical caller. Build with normal analyzers and warnings as errors. SourceSdk requires explicit `RpfRepositoryRoot`, `RpfReferenceDirectory`, `CandidateRuntimeDirectory`, and full `RPFCompilerPath`; use current six normal references and a complete matching private runtime. To retain a BEFORE build, put AFTER output in a new `ArtifactsPath`.

The metadata reader CLI accepts public-reference directory, core-reference directory, own candidate-reference directory and a new output path (see its source). The BodyAudit CLI accepts only the before and after **own** non-reference PresentationCore implementations and writes its full JSON report to stdout. Never pass Microsoft bodies to it. Dependency paths in the small tool projects identify the retained build environment; `MetadataLoadContextPath` is overridable.

The permanent test checks each complete name/value set, underlying type, public/sealed enum shape, owner, absence of attributes, static/literal field properties and runtime value count. It makes no operational accessibility, performance or lifetime claim. See [the user guide](../../automation-enums.md).

## Preserved setup and style history

Initial product/test builds rejected only new style diagnostics; numeric declaration order and explicit loops preserve every canonical value and assertion. SOURCE004 moves the audit's identical helper bodies from top-level local functions to a static class to avoid pathological analyzer compile time; no analyzer was disabled. The first tool build was explicitly terminated and is not a pass. An intermediate test retry started before a failed text-edit command and was aborted; its wrapper exit file is not accepted as completed compilation.

An initial independent candidate staging attempt copied retained old PC over the new PC in a new owned directory. The metadata gate correctly failed with all six missing; the wrong stage and report remain immutable. The corrected stage uses only the intended explicit PC/SX overlays. A fresh SDK host attempt supplied an already-existing evidence directory and failed setup with exit 134; the corrected new-directory run passes. No borrowed product or runtime was modified. These histories are hash-bound rather than copied as large logs.

The compact records pin full ignored raw reports, source checkpoints, builds and actual Csc commands. They retain exact raw/effective qualifications. Native Windows/macOS accessibility and AT-SPI2 operational integration remain outside this declaration feature.

The final runtime has independent regular managed files and fixture data. Its retained `runtimes` directory is a read-only native dependency alias to the prior coherent runtime, not an independently copied directory. The full resolved ledger traverses that alias and hashes all five resolved native files; a separate native-alias record pins both the link and real targets. Root's independent runtime uses its own regular native snapshot. No native accessibility result is inferred from these managed checks.

## Upstream test-only refresh

Main advanced from 140 to `cf021ddc` before publication. Two existing lifetime tests moved held-owner observation/release into returned `NoInlining` frames; their assertions and all product/configuration sources remain unchanged. Fresh normal WB and PF actors were compiled in new checkouts, preserving the original epoch. The current-source result is **641 fresh WB + 1,881 fresh PF + 175 retained unchanged Skia = 2,697**. The first two suites ran in separate frozen stages; the reconciled runtime contains both fresh actors and identical product bytes. `refresh-addendum001.md` and `current-cf-full-xml-proof001.json` record the exact split. No old receipt is relabelled as a new execution.
Old 140 PF Csc508 and full runtime ledgers are retained immutable at their hash-pinned raw paths; current cf Csc508/full runtime ledgers are curated directly. This avoids importing duplicate historical ledgers.

The context prerequisite is now published at `990a4ac955b47966d0da8a021fb6e045422eaab7`. `SOURCE-BINDING990001.md` records the fresh locked pull, empty selected-source/configuration diffs and passing post-pull guards. The earlier candidate-at-launch labels remain historical facts. The six enum additions are the next independent publication.

Ledger working directories: all current-cf/Csc/runtime/product/actor ledgers use absolute paths. The retained `raw-history001.sha256`, `config001.sha256`, `fixture-tool-source-final001.sha256`, `BEFORE-records.sha256` and tool/source-checkpoint ledgers use `/dev/shm/rpf-automation-enums-implementation` as working directory. `BEFORE-source-inputs.sha256` uses its `repo` subdirectory. These frozen raw paths are evidence inputs, not portable installation paths.
