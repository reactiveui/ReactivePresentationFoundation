# ExpressionConverter validation

This harness validates `System.Windows.ExpressionConverter` in the actual `RPF.WindowsBase.dll`, with forwarding through the `WindowsBase.dll` compatibility facade. Consumers reference a frozen binary actor; tests neither embed converter source nor rebuild the product.

## Public contract and oracle

[reference-metadata.json](records/reference-metadata.json) records Microsoft.WindowsDesktop.App.Ref **10.0.13** public declarations. [product-metadata.json](records/product-metadata.json) and [product-verification.json](records/product-verification.json) establish matching type, base type, flags, custom attributes and method signatures, including parameter names and attributes. The converter is public and non-sealed, derives from `TypeConverter`, has a public parameterless constructor and four public virtual, non-final overrides. It declares no public properties or fields and has no type or method custom attributes. Focused reflection checks establish oblivious (`Unknown`) reference-type parameter and return nullability and parameters without optional flags or defaults. No Microsoft method bodies or private state were inspected.

[Genuine/Calls.cs](Genuine/Calls.cs) is compiled against the canonical **10.0.13 WindowsBase** reference assembly. [caller-metadata.json](records/caller-metadata.json) retains its assembly references. The unchanged caller SHA256 is `aec5fae07c7c13ed3f953ebe831ee0c873728060cd4f723ec82db1eca028524e`.

An unmodified official **10.0.12 WindowsBase** runtime DLL is the black-box oracle. Its SHA256 is `1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713`. [oracle.json](records/oracle.json) and [product-observations.json](records/product-observations.json) match **83/83 observations**, including result type/value and exception type/message/argument name. The independently authored matrix contains:

- Fourteen capability queries across null, string, object, integer, `Expression`, converter and `InstanceDescriptor` types, all returning false.
- Fifty-six conversion calls across seven values and seven destination types, including nulls, empty strings and an object whose `ToString` throws.
- Twelve calls using a context that throws on access and null, Turkish and Arabic cultures.
- One `TypeDescriptor` discovery call for `Expression`.

`ConvertFrom` throws the standard `TypeConverter.GetConvertFromException` result. `ConvertTo` throws the standard `GetConvertToException` result: observed non-null destination types yield `NotSupportedException`, while a null destination yields `NullReferenceException`. Context and culture do not enable conversion. The converter does not serialize expressions to strings or `InstanceDescriptor` values. This evidence covers this public converter surface and does not establish general XAML, WPF binding or native UI behavior.

## Focused execution and coverage

[FocusedTests/Contracts.cs](FocusedTests/Contracts.cs) defines four tests:

1. All observations through the unchanged canonical caller match the official oracle.
2. Public declarations, oblivious nullability, the exact `Expression` converter attribute string, `TypeDescriptor` discovery and facade forwarding match the contract.
3. Subclasses retain virtual dispatch and inherited convenience-overload behavior, including subclass names in standard exception messages.
4. Loaded product and caller paths and MVIDs match independent prelaunch pins.

The collected run and separate plain run each pass **4/4** tests; see [focused-coverage.log](records/focused-coverage.log) and [focused-plain.log](records/focused-plain.log). The independent root rerun also passes **4/4** in both modes; its retained [verification](records/root/product-verification.json) and [run log](records/root/run.log.gz) preserve the outcome.

The [root coverage receipt](records/root/product-coverage-receipt.json) selects the entire `src/RPF.WindowsBase/ExpressionConverter.cs` file from one unfiltered actual product DLL/PDB [Cobertura report](records/root/coverage.cobertura.xml.gz): **4/4 executable lines (100%)**, above the **98%** minimum. The file has **0 branch sequence points**, so branch coverage is **N/A**. No source/member exclusions, line ranges, report merging or replacement implementation are used. Assembly-wide percentages do not describe this file.

## Producer and runtime integrity

The strict own-project `RPF.WindowsBase` producer [build log](records/product-build/build.log.gz) records **20.41 seconds, 0 warnings and 0 errors**. The compatibility facade [build log](records/product-build/facade-build.log.gz) records **9.35 seconds, 0 warnings and 0 errors**. [sources-before.sha256](records/product-build/sources-before.sha256), [sources-after-check.txt](records/product-build/sources-after-check.txt) and [actor.sha256](records/product-build/actor.sha256) retain source and actor integrity evidence. The frozen actor directory is `artifacts/expression-converter-composed-v6/actor`.

| Artifact | Identity |
| --- | --- |
| `RPF.WindowsBase.dll` MVID | `dadc5be3-5009-41a1-906f-1611b26c2ddb` |
| `RPF.WindowsBase.dll` SHA256 | `6c7286693247b764c9991244921a9eab9927bf1262948e54717c9a0928976b49` |
| `ExpressionConverter.cs` SHA256 | `182b6e73de58996b414c6ad31010388f2b4342f03dc399dd526cf868624ff6c6` |

[prelaunch-pins.json](records/prelaunch-pins.json) pins the original source, product DLL/PDB, caller, oracle and facade. [test-prelaunch-pins.json](records/test-prelaunch-pins.json) independently pins expected runner paths and MVIDs before execution. Runtime path/MVID checks and [collector-runtime-evidence.json](records/collector-runtime-evidence.json) identify the loaded actor during collection; collector instrumentation may change runner bytes during that run. The verifier checks exact pristine product/PDB/caller/facade hashes after collector restoration, then checks the product and caller hashes during the separate plain run; see [plain-runtime-evidence.json](records/plain-runtime-evidence.json). It also checks that original source, product, PDB and caller remain unchanged.

## Reproduction

Preserve the frozen actor and canonical caller outputs. Build the `Metadata`, `Probe`, `Genuine` and `Verify` consumer tools, then invoke the verifier with the repository root and frozen actor directory:

```bash
DOTNET_ROOT=/workspace/toolchains/dotnet \
/workspace/toolchains/dotnet/dotnet \
  validation/ExpressionConverter/Verify/bin/Release/net10.0/Verify.dll \
  "$PWD" "$PWD/artifacts/expression-converter-composed-v6/actor"
```

[Verify/Program.cs](Verify/Program.cs) supplies `CandidateDir` explicitly when building the focused consumer and sets `EXPRESSION_CONVERTER_PINS` to the prelaunch record. It invokes isolated official/product probes, metadata comparison, collected and plain focused executions, restoration checks and the existing `ChangedCodeCoverage` gate with `--file src/RPF.WindowsBase/ExpressionConverter.cs`. [product-verification.json](records/product-verification.json) retains the exact commands and exit codes. Reproduction overwrites the primary `records` outputs; the independent root results are retained separately under `records/root`.
