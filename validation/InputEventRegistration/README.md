# Input event registration validation

This fixture validates the keyboard/wheel registration section committed as
`bfd50780`. Its product scope is the selected `Keyboard.cs` initializers,
`Mouse.cs` and the four `UIElement.cs` aliases. No schema or generated source
was changed. See the [consumer guide](../../docs/input-event-registration.md).

## Retained results

The [declaration comparison](records/current/declaration-comparison.json) passed
for exactly three selected types and eight fields against
`Microsoft.WindowsDesktop.App.Ref` 10.0.13. It compares public type flags/base
types, declared field flags/types and effective `NullabilityInfoContext`
read/write states. All selected fields are public static readonly `RoutedEvent`
fields with `Unknown`/`Unknown` nullability. The retained public
[XML extract](records/current/reference-xml.xml) and
[provenance](records/current/provenance.json) establish the contract boundary:
native alias identity, routing, original owner choice and catalog publication
are candidate policies, not facts proved by declarations or XML. Official
native PresentationCore execution was unavailable on Linux. No Microsoft
implementation bodies or private-runtime injection were used.

Separate fresh processes passed `keyboard-first`, `mouse-first` and `uie-first`
initialization. Validation alone uses `RuntimeHelpers.RunClassConstructor` to
choose the order. Owner-first runs observe owner catalogs before initializing
`UIElement` and verify that owner initialization does not force its aliases.
All runs check shared identities, original owner/handler/routing metadata,
selected catalog membership and deduplication. They do not assert global catalog
counts. Product types retain `BeforeFieldInit` and have no explicit static
constructors.

Every fresh process also executes the same unchanged genuine caller compiled
only against the genuine reference assemblies, plus the typed wrapper/class
handler checks. The caller exercises all four owner fields and aliases, typed
wrapper delivery and removal. Class-handler checks additionally cover a
two-element bubble/tunnel route and delivery through the aliases after wrapper
removal. Before/after and executed-copy SHA-256 manifests retain binary identity.
Runner and focused projects reference actual product DLLs and do not rebuild
the product or link product source.

The root rerun passed all three focused tests and the 98% changed-code gate:
**8/8 executable changed lines (100%) and 0/0 branches (N/A)**. This is initializer
coverage, not whole-assembly coverage. The
[receipt](records/current/coverage-receipt.json) uses the historical
[changed-line manifest](records/current/changed-lines.json) and the single
unmerged collector report, committed losslessly as
[coverage.cobertura.xml.gz](records/current/coverage.cobertura.xml.gz).
The generated HTML report is excluded from retained evidence.

The strict composed PresentationCore Release build passed in **22.64 seconds**
with **0 warnings and 0 errors**. Its output SHA-256 was
`2B73C6E5AE23E7E42CA6CBD976111D3915FF8FFBBD00ADBBE4BA4058CD31584A`.
The [build log](records/current/composed-build/build.log) and before/after source
and dependency manifests pin the composed inputs, including separate parent
storage work. They do not make that work part of this section's coverage.

Deferred work is explicit: `TextCompositionManager`/`TextInput`, typed keyboard
focus registration and the schema `GotFocus` alias issue. These results do not
claim coverage for those features or a full test suite.

## Reproduction

Run from the repository root with the toolchain activated, the reference package
available through `NUGET_PACKAGES`, and the required Release `net10.0` product
and dependency outputs prepared in their own-project output directories.
Use a new output directory to preserve the retained records:

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
review_dir=$(mktemp -d /workspace/ReactivePresentationFoundation/artifacts/input-registration-review.XXXXXX)
dotnet build validation/InputEventRegistration/Genuine -c Release
dotnet run --project validation/InputEventRegistration/Metadata -c Release -- /workspace/ReactivePresentationFoundation "$review_dir/metadata"
dotnet build validation/InputEventRegistration/Runner -c Release
dotnet build validation/InputEventRegistration/FocusedTests -c Release
dotnet validation/InputEventRegistration/Runner/bin/Release/net10.0/Runner.dll keyboard-first
dotnet validation/InputEventRegistration/Runner/bin/Release/net10.0/Runner.dll mouse-first
dotnet validation/InputEventRegistration/Runner/bin/Release/net10.0/Runner.dll uie-first
dotnet validation/InputEventRegistration/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$review_dir/focused"
```

The metadata tool records the current tree and derives parts of its manifest
from the current uncommitted diff. After the product commit, that newly generated
manifest does not reconstruct the original change. The retained `baseline.txt`
and `product.diff` describe the historical capture. For new product changes,
prepare a manifest against the intended baseline; do not treat empty current
diff ranges as proof for this committed section.

To verify the retained report against its retained scope, decompress into the
fresh directory. The receipt hashes the uncompressed XML, not the gzip archive:

```bash
gzip -dc validation/InputEventRegistration/records/current/coverage.cobertura.xml.gz > "$review_dir/retained-coverage.cobertura.xml"
dotnet run --project validation/ChangedCodeCoverage -c Release -- --source-root /workspace/ReactivePresentationFoundation --report "$review_dir/retained-coverage.cobertura.xml" --manifest validation/InputEventRegistration/records/current/changed-lines.json --receipt "$review_dir/retained-coverage-receipt.json"
```

This verification also requires the matching historical source files. Build logs,
input manifests, invocation records and process outputs under `records/current`
are historical evidence; a rerun against different product binaries produces a
new result and must retain its own provenance.
