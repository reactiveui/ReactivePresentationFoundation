# Class-handler validation

This fixture validates both `EventManager.RegisterClassHandler` overloads and
actual `UIElement.RaiseEvent` dispatch. The implementation is committed in
`7386b152`; the retained captures describe the source state when collected,
including the then-uncommitted section. See the
[consumer guide](../../docs/class-event-handlers.md) for current behavior.

## Evidence and scope

Five focused tests passed with zero failures or skips:

- `HierarchyRoutingHandledAndMulticast`: direct/bubble/tunnel delivery,
  derived-before-base and class-before-instance ordering, registration order,
  multicast entries and changes to `Handled`.
- `InputHooksKeepPrecedence`: the existing RPF hook-first policy and handled
  eligibility.
- `SnapshotMutationReentrancyAndFailureCleanup`: route/registration mutation,
  nested raises, same-argument reentry and cleanup after callback failure.
- `ValidationCompatibilityAndDelegateIdentity`: null/type/signature checks,
  stored ContentElement registration, duplicates, custom adapters and original
  invocation delegate identity.
- `GenuineCallerAndDeclarations`: canonical declarations and execution of the
  unchanged caller compiled against genuine reference assemblies.

Public metadata/XML from `Microsoft.WindowsDesktop.App.Ref` 10.0.13 establishes
both overload signatures, names, flags, parameter defaults and effective
`NullabilityInfoContext` read/write states. Reference parameters are `Unknown`;
`bool` and `void` are `NotNull`. See [declaration comparison](records/declaration-comparison.json).
No Microsoft implementation bodies or private fields were inspected. Genuine
reference compilation followed by RPF execution verifies caller compatibility,
not native WPF runtime behavior.

The single unfiltered collector report covers the full new
`EventManager.ClassHandlers.cs` and all added/modified old-file lines in
`EventManager.Registry.cs` and `UIElement.cs` selected by the retained manifest.
Both captures achieved **35/35 executable lines and 32/32 branches (100%)**,
passing the 98% gate. This is changed-section coverage, not whole-file or whole
product coverage. Tests use actual product DLL references, not source modules.

## Separate immutable captures

The files directly under [records](records/) retain the first capture,
including its source/dependency stability checks, initial failed builds,
metadata, genuine caller hashes, execution inputs and losslessly compressed
collector report. Its PresentationCore SHA256 is
`143CB8E156D25765C0B50CACF10B4F6AB83502FF58C36806BD5EFE0B4596ADBF`.
[Capture notes](records/capture-notes.json) explain the original section baseline
and the metadata utility's later output-path/baseline-only evolution;
`Metadata.capture.cs.txt` preserves its capture-time source. The differing
historical baseline fields must not be treated as a fresh HEAD diff: the
retained changed-line manifest is the authority for this section's coverage.

Root independently reran all five tests, including the unchanged genuine
caller, against a newly composed Release build with the merged upstream
automation enums and new WindowsBase/System.Xaml producers. Its evidence is
separate in [records/composed-main](records/composed-main/), preserving the
first capture unchanged. The strict PresentationCore build had zero warnings
and errors; product sources and dependencies were stable across that build.
The executed hashes in [execution inputs](records/composed-main/execution-inputs.sha256)
include:

| Product | SHA256 |
| --- | --- |
| PresentationCore | `49517245629af17b3f7cf2e273aba36bd36a119e934b71d84d940d1b8588b966` |
| RPF.WindowsBase | `d7b569ab0f84bfa20014c1619f0b5964420d519c91c44dbdfa967e7e817f11b5` |
| System.Xaml | `758743fd416657e20ff85b4d92bf166b20d2aadc9c7978ff3c0c7a9b00d13753` |

The genuine caller DLL remained
`4CCD7402A75BCDDDA101983895997DEFEFADB3439E8E95FC524EBE59E5581B07`.
The original metadata capture remains applicable to the unchanged three owned
product files; it does not claim the newly added automation enums. See the
[composed provenance](records/composed-main/provenance.json) and
[coverage receipt](records/composed-main/changed-coverage.json).
Independent ASTRA read-only review found no material correctness defect.
These are historical pinned producer/execution inputs, not promises that later
build output paths still contain the same binaries.

## Limits

Native official WPF execution was unavailable on Linux. Hook-first ordering,
class/delegate validation and snapshot details are explicit RPF policies.
Class callbacks run derived-before-base, before instance callbacks; each
multicast member checks its own handled eligibility. Adapters preserve original
delegates and existing virtual invocation behavior. Registry publication and
individual class-hierarchy snapshots are locked, but route-wide snapshots are
not globally atomic against concurrent registration. Callback-time mutation
cannot change the already captured active route; nested raises capture anew.
`ContentElement` registration is stored without content delivery. There is no
`UIElement3D` implementation, mixed content route or native input/device claim.

## Safe reproduction

Use a fresh artifact directory and prepared, coherent actual product Release
outputs. The captured SDK was `11.0.100-rc.2.26504.105`, targeting `net10.0`.
`ProductConfiguration` selects product paths separately from fixture `-c` and
defaults to `Release`. The genuine caller is compiled only against genuine
reference assemblies and consumed from `Genuine/bin/Release/net10.0`.

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
dotnet build validation/ClassEventHandlers/FocusedTests/FocusedTests.csproj -c Release -p:ProductConfiguration=Release -p:UseSharedCompilation=false -m:1 --no-restore --disable-build-servers -v:minimal
dotnet run --project validation/ClassEventHandlers/FocusedTests/FocusedTests.csproj -c Release --no-build --no-restore -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/class-handler-review-new
```

The metadata tool defaults to writing into the frozen original records directory.
Always supply a fresh `--records` destination, with `NUGET_PACKAGES` and the
pinned reference packages available:

```bash
dotnet run --project validation/ClassEventHandlers/Metadata/Metadata.csproj -c Release --no-build --no-restore -- /workspace/ReactivePresentationFoundation --records artifacts/class-handler-metadata-review-new
dotnet run --project validation/ChangedCodeCoverage --no-build --no-restore -- --source-root /workspace/ReactivePresentationFoundation --report artifacts/class-handler-review-new/coverage.cobertura.xml --receipt artifacts/class-handler-review-new/changed-coverage.json --manifest validation/ClassEventHandlers/records/changed-lines.json
```

The retained manifest selects the captured section. If source lines move or the
comparison scope changes, prepare a new manifest for that intended baseline;
do not substitute a post-commit empty HEAD diff or overwrite either capture.
