# Duration value validation

This fixture validates the existing `System.Windows.Duration` and `DurationConverter` implementation in the root-built `PresentationCore` actor. The frozen 2026-10-16 acceptance actor is `artifacts/duration-repeat-composed-v9/actor`; its `PresentationCore.dll` SHA-256 is `db3f037a4b3bacfd8918bed6be29177d3a8321982fc669241a133ca2008f1232` and its PDB SHA-256 is `1e0e75170c99cbb2bce79cd7fd473bddf04c1d72a3e6a54cd86ed6e67f50121d`.

## Authority and limits

`Metadata` compares the complete selected public/protected surface against official `Microsoft.WindowsDesktop.App.Ref` 10.0.13 `PresentationCore.dll`. The comparison records member and parameter names, flags, defaults, modifiers, interfaces, effective recursive nullability, and attributes with their constructor signatures and typed arguments. This distinguishes attribute constructors accepting `Type` from those accepting an equivalent string payload. Both types have canonical PresentationCore ownership. `Duration` retains readonly/sequential semantics without adding interfaces. The reference's `ClassLayout.Size = 1` is a reference-assembly placeholder; real candidate storage is retained and reported separately.

`Genuine/Calls.cs` compiles solely against official WPF 10.0.13 references. The same unchanged canonical caller executes against the actual actor; its SHA-256 is `744a36ab5eafb433f3275e2d91b422e5df81520ef6ecee98d5a337a07e1c8765`.

`Oracle` attempted public operations on genuine official 10.0.12 PresentationCore with `COMPlus_ReadyToRun=0`. Native CRT module initialization blocked those operations on Linux. [The raw failure record](records/oracle-public-10.0.12.json) is retained; it is not a successful runtime oracle. No Microsoft runtime equivalence or 10.0.13 runtime behavior claim follows from these checks.

The full original C# files, English resources, MIT license, source URLs and hashes are retained in [PublicSource](PublicSource/provenance.json) and [public-source.sha256](records/public-source.sha256). They come from public `dotnet/wpf` v10.0.0 and are behavioral guidance only. Candidate tests were authored independently; their results are not Microsoft observations. Localized diagnostics and successful Windows runtime behavior remain unverified.

## Executed contract

The six focused tests cover every combination of symbolic and finite kinds, zero/tick/max boundaries, exact normalized `Compare` results, relational handling of `Automatic`, equality, hash values, overflow, and exact negative `ArgumentException(timeSpan)` behavior. They cover converter capabilities and BCL fallbacks, null destinations, invalid-format wrapping, descriptors, and culture-sensitive parsing. A custom `TimeSpan` type provider verifies that finite `Duration.ToString()` honors `TypeDescriptor`, while converter string output uses invariant default `TimeSpan.ToString()`.

Consumer integration executes actual `DoubleAnimation` duration assignment, clone and `CreateClock` for finite, `Automatic` and `Forever` values; actual `MediaMetadata.Validate()` and record-copy behavior; and closed `MediaPlayer.NaturalDuration` and `Close`. Source review also confirms guarded symbolic-duration access in Clock. These checks do not exercise media playback or prove all animation timing behavior.

## Frozen acceptance evidence

| Evidence | Worker records | Independent root review |
| --- | --- | --- |
| Complete constructor-aware metadata | PASS | PASS |
| Plain focused execution | 6/6 | 6/6 |
| Unfiltered collector execution | 6/6 | 6/6 |
| Whole production files, executable lines | 59/59 (100%) | 59/59 (100%) |
| Whole production files, branches | 62/62 (100%) | 62/62 (100%) |
| Post-run restored inputs | 49/49 | 49/49 |

Worker evidence is under [records](records/final-verification.json). Independent root evidence is separate under `artifacts/root-duration-value-review-v9/` and `artifacts/root-duration-value-review-v9.log`, including its own metadata receipt, prelaunch manifest, test logs, restoration receipts and whole-file coverage receipt. Root retains compact raw coverage and acceptance records. These are dated, actor-specific measurements, not a live repository parity percentage.

The coverage gate selects the complete `src/RPF.PresentationCore/Duration.cs` and `DurationConverter.cs` files, with no executable-range narrowing. Each acceptance result uses one actual-DLL unfiltered Cobertura report: no module, source or member filters, no merged reports. Both line and branch results exceed the required 98%. The collector's overall module percentage includes unrelated executed assemblies and is not the changed-file gate result.

Before launch, the C# `Prelaunch` launcher checks 49 actor, runner and unchanged canonical-caller inputs, pinning paths, SHA-256 values and MVIDs in an immutable manifest. Runtime assertions check loaded PresentationCore, canonical caller, RPF.WindowsBase, System.Xaml and RPF.Core paths and MVIDs against those prebound identities. Frozen originals are checked during collection. Instrumented runner bytes need not retain pristine hashes during collection; exact original hashes are checked after restoration, following both plain and collector runs.

Root's strict production builds succeeded with zero warnings and zero errors: PresentationCore in 35.77 seconds and PresentationFramework in 51.28 seconds. Their logs are under `artifacts/duration-repeat-composed-v9/`. The source preflight imports the repository analyzer/documentation configuration and passed with zero warnings/errors. Earlier source-preflight or fixture-development failures are historical diagnostics, not acceptance results. Product builds, independent root review and retained records are owned by root.

Frozen source SHA-256 values:

| Production file | SHA-256 |
| --- | --- |
| `Duration.cs` | `752cd07dae34f9a956394418a3d40b75f791baaa4f364e28bb906efa7312954a` |
| `DurationConverter.cs` | `b540780ee1b73af939c5c89f0750e25adbd0d18a5feba5b449cd45e1e4553003` |

## Replay

From the repository root, using the retained fixture inputs and released actor:

```sh
validation/DurationValueParity/RunGuarded.sh \
  /workspace/ReactivePresentationFoundation/artifacts/duration-repeat-composed-v9/actor \
  /workspace/ReactivePresentationFoundation/artifacts/root-duration-value-review-v9
```

The script builds only validation helpers, compares canonical metadata, launches plain and unfiltered collector runs, verifies restoration and gates both complete production files. The selected output directory is rewritten by replay; use a fresh records directory when preserving the dated acceptance evidence. Actor product builds are a separate root-owned prerequisite.
