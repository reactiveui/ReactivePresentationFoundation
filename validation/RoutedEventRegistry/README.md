# Routed-event registry validation

This fixture validates the registry section committed as `74aff00c`, limited to
`src/RPF.PresentationCore/EventManager.Registry.cs` and the selected changes in
`src/RPF.PresentationCore/RoutedEvent.cs`.

## Retained evidence

The [provenance](records/provenance.json) separates public XML contracts from
candidate policies. The actual-product Release fixture passed three tests:
public registry contracts/candidate policies, concurrent registration/ownership
and snapshots, and execution of an unchanged genuine reference-compiled caller.
With `SourceLinked=false`, it references actual product DLLs and links no product
source. The separate isolated source-linked fixture passed two tests; it omits
the genuine caller test and imports the strict product analyzer configuration.
Its result supplements the actual-product result.

Both coverage gates passed 54/54 selected executable lines and 28/28 selected
branches (100%; minimum 98%). The authoritative actual-product receipt is
[records/changed-coverage.json](records/changed-coverage.json), with its
[changed-line manifest](records/changed-lines.json). The isolated receipt is
[records/source-linked/changed-coverage.json](records/source-linked/changed-coverage.json).
Each uses its own unmerged collector report, retained losslessly as
`coverage.cobertura.xml.gz` in `records/actual-binary` or `records/source-linked`.
These are changed-section results, not whole-assembly coverage.

The [declaration comparison](records/declaration-comparison.json) passed against
`Microsoft.WindowsDesktop.App.Ref` 10.0.13, using public metadata and XML only.
It checks canonical names, types, flags and parameter metadata, plus recursive
effective `NullabilityInfoContext` read/write states, including array elements.
Canonical reference slots are `Unknown`; routing-strategy method value slots
are `NotNull`. The get-only property's read/write states are `NotNull`/`Unknown`.
The [additive constructor comparison](records/additive-constructor-comparison.json)
separately verifies its original annotations/defaults; it is excluded from
canonical-member equality. Scoped annotation directives repaired an initial
mismatch without changing runtime behavior. The failed audit and original
sources/results remain under `records/pre-nullability`. A method-scoped SST2306
suppression preserves the public XML's null result for unmatched owner queries.

The genuine caller compiled against genuine PresentationCore and WindowsBase
reference assemblies with no candidate compile references. Executed against RPF,
it registers an event, adds/removes a handler, raises twice and verifies one
invocation, metadata, catalog inclusion and same-identity additional ownership.
Official native PresentationCore execution was unavailable on this Linux host;
this does not establish official runtime parity. No Microsoft implementation
bodies or private-runtime injection were used.

The coordinated PresentationCore build also contains separate RoutedEventArgs
and UIElement work. The before/after source and dependency checksum files pin
stable composed inputs across that build; registry coverage owns only the two
files above. Build logs, input hashes, invocation records and metadata retain
that provenance. An earlier composed build failure is preserved separately.
Class-handler APIs/dispatch and generated registration remain future work.
No full suites or examples were run for this fixture.

## Reproduction

Run from the repository root with the required reference packages and actual
Release `net10.0` product outputs prepared. Product dependencies must exist in
their own-project output directories; the captured coordinated product build
used `BuildProjectReferences=false`.

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
dotnet build src/RPF.PresentationCore/RPF.PresentationCore.csproj -c Release -f net10.0 -p:BuildProjectReferences=false
dotnet build validation/RoutedEventRegistry/Genuine/Genuine.csproj -c Release
dotnet run --project validation/RoutedEventRegistry/FocusedTests/FocusedTests.csproj -c Release -p:SourceLinked=false -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/routed-registry-review/actual-binary
dotnet build validation/RoutedEventRegistry/FocusedTests/FocusedTests.csproj -c Release -p:SourceLinked=true -p:BaseOutputPath=/workspace/ReactivePresentationFoundation/artifacts/routed-registry-review/source-bin/
dotnet run --project validation/RoutedEventRegistry/FocusedTests/FocusedTests.csproj -c Release -p:SourceLinked=true -p:BaseOutputPath=/workspace/ReactivePresentationFoundation/artifacts/routed-registry-review/source-bin/ --no-build -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/routed-registry-review/source-linked
dotnet run --project validation/RoutedEventRegistry/Metadata/Metadata.csproj -c Release -- /workspace/ReactivePresentationFoundation artifacts/routed-registry-review/metadata
```

`SourceLinked` defaults to `true`; pass `false` explicitly for the actual-product
three-test proof. The metadata tool takes repository root and optional output
directory. Use a fresh destination to preserve retained records. Its changed-line
manifest derives from the current uncommitted diff, so after the section's commit
use the retained manifest for the pinned capture or prepare an appropriate
manifest for the intended comparison baseline.

To verify the retained actual-product report, decompress to a fresh destination;
the receipt hashes the original uncompressed XML, not the gzip archive:

```bash
mkdir -p artifacts/routed-registry-review
gzip -dc validation/RoutedEventRegistry/records/actual-binary/coverage.cobertura.xml.gz > artifacts/routed-registry-review/coverage.cobertura.xml
dotnet run --project validation/ChangedCodeCoverage -c Release --no-build -- --source-root /workspace/ReactivePresentationFoundation --report artifacts/routed-registry-review/coverage.cobertura.xml --receipt artifacts/routed-registry-review/changed-coverage.json --manifest validation/RoutedEventRegistry/records/changed-lines.json
```

Apply the same procedure to the source-linked archive for its separate report.
See [the consumer guide](../../docs/routed-event-registration.md) for registration,
lookup and synthetic-constructor behavior.
