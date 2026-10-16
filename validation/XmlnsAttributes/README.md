# Namespace attribute validation

This harness validates `XmlnsDefinitionAttribute`, `XmlnsPrefixAttribute`, and `XmlnsCompatibleWithAttribute`. Product behavior and scope are described in [the namespace attribute guide](../../docs/xaml-namespace-attributes.md).

## Retained evidence

- [baseline.json](records/baseline.json) identifies canonical reference metadata (WindowsDesktop.App.Ref 10.0.13), the independent managed runtime behavior oracle (10.0.12, ReadyToRun disabled), and effective string nullability (`Unknown`).
- [comparison.json](records/comparison.json) records exact canonical public metadata equality and matching observations for 147 constructor cases, 39 null rejections, and 252 assembly-name assignments. [product-metadata.diff](records/product-metadata.diff) is empty. [genuine-metadata.diff](records/genuine-metadata.diff) separately retains the genuine runtime's nullable, compiler-generated accessor, forwarding, and member-order differences; runtime metadata equality is not claimed.
- [genuine-caller.txt](records/genuine-caller.txt) and [product-caller.txt](records/product-caller.txt), with [caller-before.sha256](records/caller-before.sha256) and [caller-after.sha256](records/caller-after.sha256), retain successful unchanged reference-compiled caller execution.
- [actual-product-before.sha256](records/actual-product-before.sha256) and [actual-product-after.sha256](records/actual-product-after.sha256) identify the actual-product lane. Its shared actor is `artifacts/xaml-attributes-composed-v4/actor/System.Xaml.dll`, SHA-256 `df9552d203578b19727063f75388e8448fed5df8e225dba6d1b7b806c5911e12`. The strict shared build, including whitespace attributes, took 9.77 seconds with zero warnings/errors. [strict-build.txt](records/strict-build.txt), [strict-sources-before.sha256](records/strict-sources-before.sha256), and [strict-sources-after-check.txt](records/strict-sources-after-check.txt) retain the build result and source stability checks.
- [identity-coverage/receipt.json](records/identity-coverage/receipt.json) and [root/coverage-receipt.json](records/root/coverage-receipt.json) independently report 26/26 executable lines across the three whole files, zero reported branches (N/A), and a passed 98% gate. Both actual-product focused runs passed all four tests; [root/focused-tests.txt](records/root/focused-tests.txt) retains the independent run.

`FocusedTests/RuntimeIdentity.cs` runs an assembly hook before all tests. It requires `RPF_XMLNS_EXPECTED_ASSEMBLY_PATH` and `RPF_XMLNS_EXPECTED_MVID` and checks the loaded assembly's path, name/version, public-key token, and MVID. The expected MVID comes from independent PE metadata inspection of the actor **before** launching the test process, rather than from the loaded test assembly. [root/independent-prelaunch.json](records/root/independent-prelaunch.json) records actor and execution-copy equality and MVID `417df030-e25b-4ef2-9f19-b3027dc6fdfd`.

[root/runtime-identity.json](records/root/runtime-identity.json) records the loaded path and matching MVID. Its runtime SHA-256 is `30f7e791f7c073dbc08490b3c2957673362c75b411c9b104e1dd32b239c01612`, which differs from the original actor because coverage instrumentation changes runtime file bytes. This hash is explicitly not proof of original-byte equality. [root/execution-before.sha256](records/root/execution-before.sha256) and [root/execution-after-check.txt](records/root/execution-after-check.txt) verify all copied execution files after collector restoration; the agent's [runtime-postrestore.sha256](records/runtime-postrestore.sha256) retains its restoration hashes.

Coverage XML is retained as gzip. A receipt's `reportSha256` hashes the **uncompressed** XML, not the `.gz` container. Root XML is [root/coverage.cobertura.xml.gz](records/root/coverage.cobertura.xml.gz); the corresponding agent XML is [identity-coverage/coverage.cobertura.xml.gz](records/identity-coverage/coverage.cobertura.xml.gz).

## Reproduction

Use fresh output directories and receipts, preserving the retained records. Build the actual `src/RPF.System.Xaml/RPF.System.Xaml.csproj` in Release/net10.0 with strict warnings, then freeze an actor DLL/PDB and record source and actor hashes. Build `FocusedTests/FocusedTests.csproj` with `-p:ProductAssemblyPath=/absolute/path/to/actor/System.Xaml.dll`. Avoid rebuilding or overwriting the actor during coverage collection.

After the execution directory contains the actor copy, independently inspect it before launching tests:

```bash
actor=/absolute/path/to/actor/System.Xaml.dll
execution=/absolute/path/to/fresh/tests/System.Xaml.dll
out=/absolute/path/to/fresh/receipts
mkdir -p "$out"
dotnet build validation/XmlnsAttributes/Prelaunch/Prelaunch.csproj -c Release
mvid=$(dotnet validation/XmlnsAttributes/Prelaunch/bin/Release/net10.0/Prelaunch.dll "$actor" "$execution" "$out/prelaunch.json")
export RPF_XMLNS_EXPECTED_ASSEMBLY_PATH="$execution"
export RPF_XMLNS_EXPECTED_MVID="$mvid"
export RPF_XMLNS_RUNTIME_EVIDENCE="$out/runtime-identity.json"
```

Launch the already-built focused test executable with coverage enabled and a fresh coverage output directory. Before launch, hash every copied execution file; after the collector exits and restores instrumentation, verify every hash. Retain the test output, identity JSON, raw coverage XML, gate receipt, and source/actor hashes. Evaluate whole files for the three `src/RPF.System.Xaml/Markup/Xmlns*Attribute.cs` sources at the 98% minimum. Compress the XML only after hashing its uncompressed bytes.

`Metadata` reads public metadata without inspecting implementation bodies; `Probe` records the seven-by-seven input matrix for each type. Regenerate reference/product metadata and genuine/product probe JSON into a fresh comparison directory with the filenames consumed by `Compare/Program.cs`, then run `Compare` on that directory. Compile `BinaryCaller` against the canonical reference once, retain its hashes, and run the unchanged output with the genuine managed assembly and the product actor separately, disabling ReadyToRun for the genuine run.

`SourceModule` links the three source files into an isolated assembly. Its [source-metadata.json](records/source-metadata.json) and [source-probe.json](records/source-probe.json) are source-only evidence; no source-only coverage execution is claimed. The earlier [coverage/receipt.json](records/coverage/receipt.json) records historical actual-product coverage before the loaded-identity guard was added. The final `identity-coverage/` and independent `root/` records are guarded actual-product runs. Keep the isolated metadata/probe lane separate from these actual-product coverage results. No parser integration is tested by either lane.
