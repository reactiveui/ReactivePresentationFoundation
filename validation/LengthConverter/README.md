# LengthConverter validation

This validation checks public declarations and behavior of the actual RPF `System.Windows.LengthConverter` in `PresentationFramework.dll`. The final acceptance evidence uses the built product DLL and matching PDB. The source-linked harness is retained as development evidence.

## Public contract and behavior

[reference-metadata.json](records/reference-metadata.json) records the canonical Microsoft.WindowsDesktop.App.Ref **10.0.13** declaration. [actual-metadata.json](records/actual-metadata.json) and [actual-declaration-comparison.json](records/actual-declaration-comparison.json) record the matching actual declaration: public unsealed type, `System.ComponentModel.TypeConverter` base, public parameterless constructor and four public virtual overrides. There are no declared properties, public constants or type/method/parameter custom attributes in the comparison. The comparison retains method flags, return and parameter types, and exact parameter names:

| Method | Parameters | Return |
| --- | --- | --- |
| `CanConvertFrom` | `ITypeDescriptorContext typeDescriptorContext`, `Type sourceType` | `bool` |
| `CanConvertTo` | `ITypeDescriptorContext typeDescriptorContext`, `Type destinationType` | `bool` |
| `ConvertFrom` | `ITypeDescriptorContext typeDescriptorContext`, `CultureInfo cultureInfo`, `object source` | `object` |
| `ConvertTo` | `ITypeDescriptorContext typeDescriptorContext`, `CultureInfo cultureInfo`, `object value`, `Type destinationType` | `object` |

The metadata reader inspects public declarations without loading the target assembly or reading Microsoft method bodies or private members. Its exact comparison is scoped to the fields retained in the JSON; it is not a comparison of whole assembly metadata.

[Shared/PublicMatrix.cs](Shared/PublicMatrix.cs) generates **5,645 uniquely identified observations** from genuine PresentationFramework **10.0.12**. [oracle.json](records/oracle.json) freezes those results, including exception types, argument names and messages. [actual.json](records/actual.json) and [actual-comparison.json](records/actual-comparison.json) show **5,645/5,645 matching rows, zero failures** from the actual product. The matrix exercises capability queries, numeric and custom `IConvertible` inputs, null and wrong types, enum underlying types, `Auto`/NaN/infinities, empty inputs, unit suffixes, malformed strings, overflow, cultures, null culture with a changed current culture, and a context whose members throw if accessed.

Supported suffixes are case insensitive `px`, `in`, `cm` and `pt`, with scales 1, 96, 96/2.54 and 96/72. `Auto` maps to NaN; formatting NaN produces `Auto`. Other numbers parse and format with the supplied culture, or current culture when null. Empty strings and bare supported units produce zero. Capability advertisements and execution differ deliberately: `CanConvertFrom` excludes byte, sbyte, Boolean and custom object type codes, while direct nonstring conversion delegates to `Convert.ToDouble`, including a custom `IConvertible` with culture dependent results. `CanConvertTo` advertises string and `InstanceDescriptor`, but direct conversion requires a boxed double. For descriptors the oracle records null `MemberInfo`, `IsComplete == true`, one double argument, and null from `Invoke()`; this is not evidence of callable numeric reconstruction. See the [behavior guide](../../docs/length-converter.md).

[GenuineCaller/Calls.cs](GenuineCaller/Calls.cs) compiles solely against canonical PF 10.0.13. Its unchanged DLL SHA256 is `3c8e8c1bf811e3ad64e82bc7a458b1cdd640dc3708650c31ebd1b8af6f96d49c`. [reference-caller-oracle.json](records/reference-caller-oracle.json) and [reference-caller-actual.json](records/reference-caller-actual.json) retain identical results and caller hashes. This establishes execution of the reference-compiled caller against the product actor.

## Final acceptance and coverage

[FocusedTests/Tests.cs](FocusedTests/Tests.cs) contains one TUnit test that loads the selected actual actor, checks the oracle's fixed row count and unique IDs, and compares every row. The actor collection passes **1/1**, as does the independent root rerun. Both final reports are **unfiltered** Microsoft Code Coverage collections with no coverage settings, source/member exclusions or merged reports. The acceptance gate selects the whole handwritten `src/RPF.PresentationFramework/LengthConverter.cs` file from each single report:

| Collection | Executable lines | Branches | Retained evidence |
| --- | --- | --- | --- |
| Actual product | 33/33 (100%) | 32/32 (100%) | [receipt](records/actual-coverage-receipt.json), [report](records/actual-coverage.cobertura.xml), [log](records/actual-focused.log) |
| Independent root | 33/33 (100%) | 32/32 (100%) | [receipt](records/root/coverage-receipt.json), [compressed report](records/root/coverage.cobertura.xml.gz), [compressed log](records/root/run.log.gz) |

Both exceed the **98% line and branch** minimum. The collector's 0.2% whole-PresentationFramework line summary is a different scope from the converter file gate. Earlier filtered development evidence is preserved under `records/filtered-preflight-*`, including its settings file; it is **not final acceptance evidence**. `source.json`, source comparisons and source-focused logs are likewise development records.

## Producer and integrity

The strict own-project PresentationFramework producer build completed in **50.97 seconds with 0 warnings and 0 errors**. Its original log and source integrity records reside under `artifacts/figure-length-composed-v8`; retained copies are in [records/product-build](records/product-build). The frozen product actor is `artifacts/figure-length-composed-v8/actor/PresentationFramework.dll`:

| Identity | Value |
| --- | --- |
| Actor SHA256 | `4315247b3d8a22aea8cdba6c67cef2c3ed637bcb2246db8a713f515243f819ca` |
| Actor MVID | `08cc27d4-ea8b-4dcb-9d30-e64683a9251c` |
| Converter source SHA256 | `5439ce2d7927c64761ba46b843e04049f37d0496974fa6e23c7eba07b1cd0868` |

[actual-before.sha256](records/actual-before.sha256), [actual-after.sha256](records/actual-after.sha256) and [actual-input-check.txt](records/actual-input-check.txt) retain the actor, execution-copy, caller and source checks. Independent root originals are in `artifacts/root-length-converter-review-v8`; the [root records](records/root) preserve its report, observations and before/after input checks. Collector instrumentation can temporarily change runner bytes; original actor hashes and post-collection restoration checks establish the frozen inputs. Observation hashes alone are not a claim that an instrumented DLL is pristine during collection.

## Reproduce against the frozen actor

Use the existing consumer outputs from `artifacts/length-converter-v7/focused`; they do not compile a replacement converter into the test. Keep the frozen actor untouched and copy its complete DLL/PDB dependency set into a separate execution directory, as in the independent root run. Record input hashes before collection and verify them after collector restoration. From the repository root, with those recorded directories available:

```bash
LENGTH_ACTOR="$PWD/artifacts/root-length-converter-review-v8/execution/PresentationFramework.dll" \
LENGTH_ORACLE="$PWD/validation/LengthConverter/records/oracle.json" \
LENGTH_OBSERVATION="$PWD/artifacts/root-length-converter-review-v8/observations.json" \
DOTNET_ROOT=/workspace/toolchains/dotnet \
/workspace/toolchains/dotnet/dotnet artifacts/length-converter-v7/focused/FocusedTests.dll \
  --coverage --coverage-output-format cobertura \
  --coverage-output coverage.cobertura.xml \
  --results-directory "$PWD/artifacts/root-length-converter-review-v8"

/workspace/toolchains/dotnet/dotnet run --project validation/ChangedCodeCoverage -- \
  --source-root "$PWD" \
  --report artifacts/root-length-converter-review-v8/coverage.cobertura.xml \
  --receipt artifacts/root-length-converter-review-v8/coverage-receipt.json \
  --file src/RPF.PresentationFramework/LengthConverter.cs
```

The command uses collector defaults and no coverage settings. Gate the single report without line ranges or exclusions. The retained oracle is the genuine public-call record; these checks establish converter calls and declarations on the recorded runtime configuration, not XAML parsing, binding integration, layout or native WPF execution.
