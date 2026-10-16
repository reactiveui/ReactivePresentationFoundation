# Language and whitespace attribute validation

This fixture covers the three attributes described in [the contract documentation](../../docs/xaml-language-whitespace-attributes.md). It claims metadata and ordinary CLR attribute behavior only, with no parser or loader whitespace behavior claim.

## Evidence lanes

`SourceModule` compiles the three product source files into a small signed-identity-compatible assembly. `isolated-*` records and `isolated-coverage/` describe this source-only lane; they do not establish actual-product integration.

`records/product/` captures the actual shared System.Xaml actor, metadata/probe comparisons, unchanged reference-compiled caller, loaded runtime, and copy restoration. The actor is `artifacts/xaml-attributes-composed-v4/actor/System.Xaml.dll`, SHA-256 `df9552d203578b19727063f75388e8448fed5df8e225dba6d1b7b806c5911e12`; its matching PDB SHA-256 is `503e662450b513efdf72b0bb79f67537f4f1d421cd8918eaa531063922d38522`. This initial product compile included the uncommitted namespace attributes as well as these three attributes. The retained strict build took 9.77 seconds, with zero warnings/errors and matching before/after source checks.

`records/root/` retains independent actual-product verification: all three focused tests passed, exact canonical metadata, loaded identity/path/MVID/SHA, coverage receipt, source/PDB scope, and execution-file restoration checks. The product MVID is `417df030-e25b-4ef2-9f19-b3027dc6fdfd`. Root independently extracted that MVID from the unchanged actor **after** the test run and compared it with the observed runtime MVID. This was a retrospective comparison, not a prelaunch expected-MVID guard. The test checks assembly name/version/token and a nonempty MVID; it records the actual path and hash.

Coverage instrumentation temporarily changes the copied execution DLL: agent and root runtime hashes differ from the actor and from each other. `product/test-copies-before.sha256`, `product/test-copies-after.sha256`, and root's execution checks establish restoration; actor before/after hashes remain equal. Do not treat an instrumented runtime hash as the pristine actor hash.

The agent and root actual-product runs each passed `PreserveLanguageNames`, `MarkerContracts`, and `AttributeInheritance` (3/3). The shared direct fixture checks null/reference retention, unusual strings, equality/Match/TypeId/default behavior, marker construction, class-only single-use inherited usage, direct lookup, inherited lookup, and derived replacement. The unchanged caller was compiled against the pinned 10.0.13 reference and also passed against genuine, isolated, and actual-product assemblies; before/after caller hashes are retained.

The canonical 10.0.13 reference has Unknown nullable states for the language constructor parameter, property, and getter return. The separate genuine 10.0.12 behavior oracle has Nullable states plus compiler/forwarding metadata; `genuine-metadata.diff` retains those differences. Empty isolated/product metadata diffs establish equality only to the canonical captured projection. Probe comparisons establish only the exercised behavior.

Whole-file executable coverage is 2/2 lines (100%) for `XmlLangPropertyAttribute.cs`, with 0/0 branches (N/A), in isolated, agent actual-product, and root actual-product receipts. `source-scope.json` binds product metadata and matching portable PDB to all three source hashes: the language constructor/getter have three sequence points on two lines; each marker's implicit constructor has zero source sequence points and zero executable source lines. Marker coverage is N/A, never a manufactured 100%. The collector's low whole-assembly percentage is outside this selected-file gate.

## Reproduction

Use `records/capture-commands.json` as the command manifest. Its absolute toolchain paths describe this provisioned workspace. Keep frozen records intact and choose a fresh output directory for every run. The following repeats the actual-product focused lane using the retained actor; it does not rebuild that actor or claim a fresh strict product build.

```bash
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
fresh=$(mktemp -d /workspace/whitespace-repro.XXXXXX)
actor=/workspace/ReactivePresentationFoundation/artifacts/xaml-attributes-composed-v4/actor/System.Xaml.dll
dotnet build validation/WhitespaceAttributes/FocusedTests -c Release -p:ProductAssemblyPath="$actor" --nologo
sha256sum "$actor" validation/WhitespaceAttributes/FocusedTests/bin/Release/net10.0/System.Xaml.dll > "$fresh/before.sha256"
RPF_WHITESPACE_RUNTIME_EVIDENCE="$fresh/loaded-runtime.json" dotnet validation/WhitespaceAttributes/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$fresh"
sha256sum -c "$fresh/before.sha256" > "$fresh/restoration.txt"
dotnet run --project validation/ChangedCodeCoverage -c Release -- --source-root /workspace/ReactivePresentationFoundation --report "$fresh/coverage.cobertura.xml" --receipt "$fresh/receipt.json" --file src/RPF.System.Xaml/Markup/XmlLangPropertyAttribute.cs
dotnet build validation/WhitespaceAttributes/Scope -c Release --nologo
dotnet validation/WhitespaceAttributes/Scope/bin/Release/net10.0/Scope.dll "$actor" "$fresh/coverage.cobertura.xml" /workspace/ReactivePresentationFoundation "$fresh/source-scope.json"
```

Build `Metadata` and `Probe` with `dotnet build validation/WhitespaceAttributes/<project> -c Release --nologo`, then use their exact argument order from the manifest and fresh output paths. Compare metadata to `records/reference-metadata.json`, and compare normalized public observations to `records/genuine-observations.json`. For the isolated lane build `SourceModule` and point probes and `ProductAssemblyPath` at its output in a separate run. For binary compatibility, build `BinaryCaller` once against its pinned reference, stage unchanged `BinaryCaller.*` into fresh genuine/product directories with the selected `System.Xaml.dll`, and run with `COMPlus_ReadyToRun=0`; retain before/after caller hashes. Do not rebuild the caller against the product.
