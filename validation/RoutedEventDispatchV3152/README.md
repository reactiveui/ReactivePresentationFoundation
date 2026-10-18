# Routed handler dispatch: validation record

The final source for this slice is `src/RPF.PresentationCore/RoutedEventArgs.cs`
and `src/RPF.PresentationCore/RoutedEventHandlerInfo.cs`. Reviewed snapshots are
retained in [evidence/final-source](evidence/final-source/); their SHA256 values
are in the coverage receipt below. Its upstream authority is pinned below. This
record distinguishes current root executions from older fixture history and
from Windows runtime evidence.

## Current root execution

The cited build, test and coverage-run receipts and text reports are also
retained in [evidence/execution](evidence/execution/) so this record remains
reviewable after temporary work directories are removed. No compiled product
or test binaries are retained here.

- Strict Release PresentationCore builds passed with warnings as errors for
  `net10.0` (`/workspace/scratch/routed-owner-build-v3658/receipt.json`) and
  `net8.0`, `net9.0`, `net11.0`
  (`/workspace/scratch/routed-owner-four-targets-v3678/`): all exit 0.
- The focused test project built strictly:
  `/workspace/scratch/routed-focused-build-v3670/receipt.json` (exit 0).
  The product-DLL focused run passed **10/10**:
  `/workspace/scratch/routed-tests-v3673/receipt.json` and `stdout.log` (exit 0).
- Fresh selected public/protected metadata extraction and exact raw comparison
  passed for both types against genuine 10.0.13 reference **and runtime**
  assemblies. All six extractions and four comparisons exited 0. The root
  receipt and raw comparison JSON, process exits and input pins are retained in
  [evidence/metadata-v3664](evidence/metadata-v3664/); the original execution
  receipt is `/workspace/scratch/routed-metadata-execution-v3664/receipt.json`.
  The comparison retains
  attributes, parameter names, method flags and effective nullability without
  normalization. Candidate metadata came from the fresh strict build and a
  pinned 11-DLL candidate closure (`candidate.tsv` and `packet-pins.sha256`).
  [evidence/metadata-tool](evidence/metadata-tool/) retains the comparison
  source, run script and tool pins, without copying compiled binaries.
- Root's changed-code coverage gate passed **45/45 executable lines and 18/18
  branches (100% each)** at the 98% threshold. It covers changed
  `RoutedEventArgs` ranges 116-126, 137-154 and 195-226, plus the entire new
  `RoutedEventHandlerInfo` file. Scope, per-file line/branch entries and source
  SHA256 values are retained in [evidence/coverage-v3675](evidence/coverage-v3675/)
  and originally under `/workspace/scratch/routed-coverage-v3667/`. The raw collector report is
  `/workspace/scratch/routed-tests-v3673/results/coverage.cobertura.xml`.
  The new struct itself has 16/16 lines and 10/10 branches covered; changed
  argument code has 29/29 lines and 8/8 branches. The collector's 96.5% total
  line figure includes unchanged `RoutedEventArgs` portions outside this
  changed-code gate.
- The three historical focused projects built strictly:
  `/workspace/scratch/routed-regression-build-v3668/`. Their existing
  declarations total **26** (7 RoutedEventArgs, 5 class handlers, 14 content
  routing). The v3671 run passed the first two suites; content routing passed
  13/14, with `GenuineUnchangedReferenceCompiledCallerAndSelectedMetadata`
  failing in its existing contract at `Contracts.cs:168`. See
  `/workspace/scratch/routed-regression-tests-v3671/`. That assertion demanded
  four nonvirtual methods based on an old snapshot. Current selected candidate,
  genuine reference and runtime metadata are retained in
  [evidence/content-selected](evidence/content-selected/) and byte-identical, SHA256
  `2fdd7e1b47f070e3a2d6eb9d4c6aeec5ad825e2fd16277e9f0ab9a1adc5ed69c`:
  two-argument `AddHandler`, `RemoveHandler`, and `RaiseEvent` are final virtual
  new-slot interface implementations; three-argument `AddHandler` is ordinary
  nonvirtual. The test assertion was corrected to these flags, and its strict
  build passed (`/workspace/scratch/content-regression-build-v3681/receipt.json`).
  Its corrected rerun passed **14/14** with exit 0 at
  `/workspace/scratch/content-regression-tests-v3683/receipt.json`. Across the
  current focused and historical regression projects, **36/36** tests pass:
  10 new dispatch, 7 argument, 5 class-handler and 14 content-routing tests.

The source files in the coverage receipt must remain byte-identical to the
reviewed files; any subsequent source change requires fresh build, metadata,
focused tests and coverage. Linux execution and matching metadata do not prove
native Windows routing, device/input behavior or runtime equivalence.

## Source authority

The [authority directory](authority/) retains exact upstream `RoutedEventArgs.cs`,
`RoutedEventHandlerInfo.cs`, `Strings.resx`, the complete MIT license, and a
historical `Microsoft.WindowsDesktop.App.Ref` 10.0.13 struct metadata row. Source
commit: `4726a1a94599e1c2aa090f5326e2ca930f016c7d` in
[dotnet/wpf](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d).
The upstream paths are under `src/Microsoft.DotNet.Wpf/src/PresentationCore/`:
`System/Windows/RoutedEventArgs.cs`, `System/Windows/RoutedEventHandlerInfo.cs`
and `Resources/Strings.resx`; the license is repository-root `LICENSE.TXT`.
[authority/SHA256SUMS](authority/SHA256SUMS) pins retained bytes. The recovered
source archive's recorded SHA256 is
`468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`.
The historical metadata row is not the fresh comparison result. Adapted product
files retain the complete .NET Foundation MIT notice.

The [consumer guide](../../docs/routed-event-handler-info.md) describes the
struct and two-argument bridge. The canonical base fallback validates handler,
target and event, and retains `DynamicInvoke` exception wrapping. Existing
registration adapters retain their separate behavior. This slice adds no
`UserInitiated` lifecycle, setter-security guard or native input claim. The
[earlier RoutedEventArgs record](../RoutedEventArgs/README.md) remains historical
and does not verify the current slice.
