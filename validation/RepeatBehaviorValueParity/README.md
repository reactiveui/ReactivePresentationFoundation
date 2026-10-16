# RepeatBehavior value validation

This validation covers the existing `RepeatBehavior` and new `RepeatBehaviorConverter` against canonical WPF 10.0.13 declarations and retained official MIT WPF v10.0.0 source guidance. The 2026-10-16 frozen snapshot passed root's independent 9/9 focused tests and a whole-file coverage gate of 84/84 executable lines and 50/50 branches (100%). The genuine Windows Desktop 10.0.12 public runtime probe is native-blocked on Linux; this is not a genuine runtime behavior parity result.

## Reproduce the guarded actor run

From `/workspace/ReactivePresentationFoundation`, with the frozen actor and canonical caller available:

```bash
bash validation/RepeatBehaviorValueParity/RunGuarded.sh /workspace/ReactivePresentationFoundation/artifacts/duration-repeat-composed-v9/actor
```

The script activates `/workspace/setup/activate.sh`, sets `DOTNET_PROCESSOR_COUNT=2`, verifies frozen source/caller hashes, builds only validation projects, compares actor metadata, runs focused actual-DLL coverage, verifies postcollection restoration, and applies the shared ChangedCodeCoverage gate to both complete product files. It does not build product projects. It writes `records`, so retain an existing receipt before rerunning. Root owns the independent review and product build records.

The C# prelaunch tool compares frozen originals to runner copies, pins SHA-256, MVID and paths, and writes an immutable execution manifest before collection. Tests verify frozen originals and loaded actor/caller paths and MVIDs against that manifest. The collector may rewrite runner assemblies while collecting; postlaunch checks require exact restoration of every pinned DLL/PDB/caller. The canonical caller is compiled against the official reference assembly and is not rebuilt against the actor.

## Scope

* Full canonical public/protected and explicit `IFormattable` declarations, interfaces, flags, parameter names, oblivious nullable metadata, and exact attribute constructor signatures/blobs. `TypeConverterAttribute` must use the `Type` constructor.
* Default, signed-zero, fractional and maximum counts; zero, one-tick and maximum durations; `Forever`; cross-mode, typed, boxed, static and operator equality; deterministic canonical hashes; constructor and accessor errors.
* Composite count formatting, cultures, custom `ICustomFormatter` callbacks, malformed formats, resource callback formatting, and duration/Forever formatting that ignores `IFormattable` format/provider.
* Converter discovery/capabilities, exact tokens, whitespace, repeated lowercase `x` suffixes, culture-sensitive counts, delegated BCL parse errors, nonstring/null inputs, unsupported destinations, and complete `InstanceDescriptor` round trips.
* Source-guided sequential ABI storage and managed/native 24-byte size. Reference `ClassLayout.Size = 1` is a stripped stub. Explicit defensive invalid-tag `Unsafe.BitCast` cases exercise source-guided ABI handling that ordinary public constructors cannot produce; they neither inspect private Microsoft state nor represent genuine runtime observations.

The genuine 10.0.12 attempts, including `COMPlus_ReadyToRun=0`, failed to initialize PresentationCore because `api-ms-win-crt-heap-l1-1-0.dll` is unavailable on Linux. `Guidance` retains the official dotnet/wpf v10.0.0 public C# files, resources and MIT license. `records/provenance.json` records their URLs and hashes and the distinction between declaration evidence and source guidance. BCL delegation observations are supplementary evidence, not WPF runtime observations.

## Retained identities and receipts

| Input | SHA-256 |
| --- | --- |
| Frozen actor PresentationCore.dll | `db3f037a4b3bacfd8918bed6be29177d3a8321982fc669241a133ca2008f1232` |
| RepeatBehavior.cs | `c89cd45c8d59d20131f218b8ce560216f9af92e45accb1525c407c4f08284b7c` |
| RepeatBehaviorConverter.cs | `a775505e6c653715ef7863b41bf15c027a751e687392532861ea04d604f7ac51` |
| Genuine/Calls.cs | `e1ff0f092affa31b5df2ca0e26d7a33c3e77d3e31aeffaaea79eaae8697e216d` |
| Canonical-compiled RepeatBehaviorValueParity.Genuine.dll | `315c3b5f4deb7a7e1687341ebc89a49110144d8af431f6a0c045c081014fd94d` |

Root's independent review log is `artifacts/root-repeat-behavior-review-v9.log`. Detailed evidence remains in `records/actor-contract-receipt.json`, `records/prelaunch-manifest.json`, `records/execution-inputs.json`, `records/postlaunch-manifest.txt`, `records/postlaunch-inputs.txt`, `records/actor-tests.txt` and `records/whole-files-coverage-receipt.json`. The latter names the single unfiltered actual-DLL Cobertura report, its hash and the complete-file source hashes; no report merging or collection filters underpin the selected-file gate. Overall assembly coverage in the raw report is much lower and is not the claimed scope.

The root-retained strict product builds passed with zero warnings/errors: PresentationCore in 35.77 seconds and PresentationFramework in 51.28 seconds. These product builds and root's independent review are distinct from worker preflight evidence. `records/consumer-audit.json` records the reviewed Timeline, Clock, MediaTimeline and BAML consumers; no consumer edits were required. See [the behavior notes](../../docs/repeat-behavior.md) for the supported behavior and its limits.
