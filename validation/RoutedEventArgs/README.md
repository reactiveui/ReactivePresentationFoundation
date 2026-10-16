# RoutedEventArgs validation

This fixture validates the section committed as
`c928537c92555463d097cfc05b4dd63fff6c9ec7`, compared with baseline
`174f1fcbf6544ab9962da05c6239e1e5d1ae911c`. It references actual product DLLs
and links no product source. The seven focused tests cover:

- An unchanged caller compiled against genuine reference assemblies executing RPF.
- Source identity, original-source history, reentry and callback exceptions.
- Base virtual dispatch, compatible delegates, targets, multicast and failures.
- Active-route guards, source/input hooks, nested routes and recovery.
- Virtual dispatch through every registration kind and typed input accessors.
- Custom adapter reentry, replacement delegates and exception cleanup.
- Source history across bubble, tunnel and direct routes and argument reuse.

## Evidence and limits

[records/provenance.json](records/provenance.json) records the capture scope and
candidate policies. The Release run passed all seven tests. Its single unfiltered
actual-product-DLL coverage report selected every added/modified product line in
`RoutedEventArgs.cs` and `UIElement.cs` against the baseline: **63/64 executable
lines (98.4375%) and 36/36 branches (100%)**, passing the 98% gate. The sole
uncovered line is the catch-closing sequence point after
`ExceptionDispatchInfo.Throw`, which cannot return. No collector source/member
exclusions or report merging were used. Registry edits are outside this section's
manifest; this is neither whole-assembly nor registry coverage.

Root independently reran the seven tests and coverage gate. Independent ASTRA
review found no defect. The retained report is compressed losslessly as
[records/coverage.cobertura.xml.gz](records/coverage.cobertura.xml.gz); the selected
ranges and result are in [records/changed-lines.json](records/changed-lines.json)
and [records/changed-coverage.json](records/changed-coverage.json).

[records/declaration-comparison.json](records/declaration-comparison.json) reports
an exact match for public/protected declarations and effective
`NullabilityInfoContext` states against `Microsoft.WindowsDesktop.App.Ref`
10.0.13. It covers the three constructors, four properties and protected virtual
hooks, including flags, parameter names/types and defaults. Reference values have
`Unknown` nullable states; `bool` and `void` have `NotNull` states. Only public/
protected reference metadata and XML were inspected, with no Microsoft method
bodies or private fields inspected or executed.

The genuine caller was compiled solely against the 10.0.13 PresentationCore and
WindowsBase reference assemblies, without candidate compile references. That
unchanged binary executes against RPF. This establishes candidate execution and
reference declaration compatibility. Official PresentationCore execution on this
Linux host is blocked by DirectWriteForwarder module initialization; no native
shim was supplied. Exact null/source identity rules, constructor callback timing,
reentry, active-route no-ops, nested cleanup and adapter/fallback dispatch remain
native-unverified candidate policies. The
[consumer guide](../../docs/routed-event-arguments.md) separates them from the
public XML contracts. Native input execution and class-handler APIs remain
outside this fixture's claim.

## Pinned build and executed inputs

These are historical binary receipts, not claims about whatever DLLs currently
occupy the output paths. A coordinated strict composed PresentationCore Release
build included the parallel registry section after this section's two product
files were refrozen. Its successful log is retained verbatim as
[records/product-build.txt](records/product-build.txt). This fixture did not
perform a second product build. Unchanged dependencies were reused from their
own-project Release outputs; this does not claim all producers were rebuilt at
the capture HEAD.

[records/execution-inputs.json](records/execution-inputs.json) verifies that the
copied/executed binaries match their recorded own-project outputs:

| Input | SHA256 |
| --- | --- |
| PresentationCore.dll | `51E3A8F94EB4D4E55EC820A7CA22A91E37172C1DC617181657706B81B654D12B` |
| PresentationCore.pdb | `90D1A3C8403970C530B61A06CC64C68A8B8AD6104F3873C9927E9D5422B6C3C9` |
| RoutedEventArgs.Genuine.dll | `BD72A530C9ACF8769A397B760C9CDC6E37663652F062E14B151123215CABDD47` |
| RPF.WindowsBase.dll | `74D90262AC391A5B3174D09163AD19D8F0A3353DF9751E7AF85775AA81B92561` |
| System.Xaml.dll | `7881C66874C80064D23E9684A234528F1DB6E3D532F50D7E6614FA5888A06D42` |
| RPF.Core.dll | `EF882DCE4759EF38504DDFBF6B26769633504FCCD85589073C903C13D1AA630B` |

Source/configuration, caller, reference and binary hashes are retained in
[records/input-sha256.txt](records/input-sha256.txt). Build, metadata, test and gate
logs accompany the receipts.

## Running without overwriting the capture

Prepare the actual own-project Release product outputs and genuine Release
caller first. The fixture's DLL references are fixed to `Release/net10.0`.
From the repository root, use a fresh results directory:

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
dotnet build validation/RoutedEventArgs/FocusedTests/FocusedTests.csproj -c Release -p:UseSharedCompilation=false -m:1 --no-restore --disable-build-servers -v:minimal
dotnet run --project validation/RoutedEventArgs/FocusedTests -c Release --no-build --no-restore -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/routed-event-args-review
dotnet run --project validation/ChangedCodeCoverage --no-build --no-restore -- --source-root /workspace/ReactivePresentationFoundation --report artifacts/routed-event-args-review/coverage.cobertura.xml --receipt artifacts/routed-event-args-review/changed-coverage.json --manifest validation/RoutedEventArgs/records/changed-lines.json
```

The pinned manifest applies to the captured section and report/source pairing.
For later source edits, prepare ranges for the intended baseline before treating
new coverage as evidence. The metadata utility writes directly into `records`;
run it only in an isolated copy when preserving these historical receipts.
