# Resource reference exception validation

This retained audit covers the runtime change committed as `68ad1228`, relative
to `fc87692a`. See [the behavior note](../../docs/resource-reference-exception.md).
Records describe the pinned products, not arbitrary later workspace builds.

## Evidence and scope

- `records/reference-metadata.json`, `candidate-metadata.json`, and
  `declaration-comparison.json` compare the complete selected public/protected
  exception declarations against Microsoft.WindowsDesktop.App.Ref 10.0.13:
  constructors, `Key`, formatter override, attributes, parameter names, flags,
  defaults, modifiers, and recursive nullability. They also compare the selected
  `FrameworkElement` lookup signatures. Effective reference nullability is
  `Unknown`; Microsoft implementation bodies/private fields were not inspected.
- `Oracle/Program.cs` runs an independently authored public/protected managed
  exception probe against unmodified official
  Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.12 with
  `COMPlus_ReadyToRun=0`, and against the candidate. The default constructor,
  25 message/key combinations, formatter round trips and serialization edge
  cases match (`records/oracle-comparison.json`). This does not establish
  10.0.13 runtime behavior. No BinaryFormatter or private implementation
  injection was used.
- Official `FrameworkElement` construction failed during native C++ module
  initialization on Linux, requiring `api-ms-win-crt-heap-l1-1-0.dll`; the exact
  failure is retained in `records/oracle-runtime-10.0.12.json`. Local/ancestor,
  merged-dictionary, application and stored-null lookup checks establish candidate
  policy, not official runtime equivalence. Exact localized diagnostic text,
  dispatcher unhandled-exception delivery and system-resource fallback remain
  unverified.
- `FocusedTests/Contracts.cs` contains five passing tests: constructor/key
  behavior; formatter state/key identity round trips; null/missing/duplicate
  serialization state failures; absent versus stored-null lookup across scopes;
  and execution of the unchanged genuine caller. `Genuine/Calls.cs` was compiled
  only against official 10.0.13 PresentationFramework/PresentationCore/WindowsBase
  references, then executed unchanged against candidate outputs. Both collected
  and independent plain runs passed 5/5; no product rebuild occurred between them.
  Root independently reran all five tests and the changed-code coverage gate
  against the same frozen products; both passed.
- The single unfiltered actual product DLL/PDB coverage report selects the whole
  exception file and every added/modified `FrameworkElement` line from the retained
  baseline diff: **16/16 executable lines and 6/6 branches (100%)**, passing the
  98% gate. See `records/changed-lines.json`, `changed-coverage.json`,
  `coverage-gate.txt` and `coverage.cobertura.xml.gz`. There are no source/member
  exclusions or merged reports, and this is not whole-framework coverage.

## Product identity and build

`records/product-build.txt` records the actual PresentationFramework product
build with repository root props/targets active, no compiler/analyzer override,
and **0 warnings, 0 errors**. The recorded command was:

```sh
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -c Release -f net10.0 -p:BuildProjectReferences=false -p:UseSharedCompilation=false -m:1 --no-restore --disable-build-servers -v:minimal
```

The executed `PresentationFramework.dll` SHA-256 is
`5b81bd9a3b89cd54ce7c9235029536fd1b6f89f9c7c76692fecb6ad197b2913f`.
`records/own-project-outputs.sha256` and `frozen-products.sha256` establish
byte-identical own outputs and frozen copies before the coordinated build slot
was released. `execution-inputs.json` records matching frozen and executed
DLL/PDB identities for all product dependencies and the unchanged caller.
`prebuild-inputs.sha256`, `input-sha256.txt`, and the verification receipts retain
input provenance. The collector temporarily instruments test-output assemblies
and restores them; execution hashes were captured after collection.

## Safe inspection and reproduction

Run hash verification from the repository root before executing retained binaries:

```sh
sha256sum -c validation/ResourceReferenceException/records/frozen-products.sha256
```

With the matching frozen products and already built focused harness available,
the plain test command avoids rebuilding current workspace products:

```sh
dotnet run --project validation/ResourceReferenceException/FocusedTests -c Release --no-build --no-restore
```

Coverage was collected with the following invocation. Use a fresh results
directory for a new run and retain its receipts separately from this audit:

```sh
dotnet run --project validation/ResourceReferenceException/FocusedTests -c Release --no-build --no-restore -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/resource-reference-exception-review-new
```

Do not replace the frozen products with later shared build outputs when assessing
these receipts. A new build requires a new dependency/hash record and validation
run. `records/provenance.json` records the original commands and limitations.
