# XamlNodeType validation

This slice validates the bounded CLR contract of `System.Xaml.XamlNodeType`. See the [contract documentation](../../docs/xaml-node-type.md). It establishes a declaration-only enum foundation and makes no claim about XAML parser, reader, writer, loader, or node-stream processing integration.

## Recorded results

- Canonical .NET 10.0.13 reference metadata matches the actual product public shape: public sealed enum, `System.Enum` base, `byte` backing field, eight named constants with values 0 through 7, no custom attributes, and no declared methods, properties, events, or interfaces. The [reference](records/reference-metadata.json) and [product](records/product-metadata.json) shapes have an empty [comparison](records/metadata-comparison.diff). The independent root [reference](records/root/reference-metadata.json) and [product](records/root/product-metadata.json) receipts agree as well.
- A genuine managed .NET 10.0.12 `System.Xaml` implementation and the actual product pass the same unchanged canonical-reference caller. The [oracle](records/oracle.json) and [product](records/product-probe.json) observations have an empty [comparison](records/probe-comparison.diff). Each checks all 256 byte values, including names/values, reference-compiled constants, default value, boxing/equality, defined values, numeric parsing, conversion, formatting, hashes, and comparison; additional cases cover named parsing, invalid inputs, invalid format, and mismatched comparison types. The exhaustive observation digest is `7670e4f476c06c2a1ed3096637e6e0f75c16ff7e84a9f8177545e58c49abba3f`. The independent root [oracle](records/root/oracle.json) and [product](records/root/product-probe.json) observations repeat these results.
- The caller binary remains unchanged: [before](records/caller-before-sha256.txt), [after](records/caller-after-sha256.txt), and empty [comparison](records/caller-unchanged.diff). Its SHA-256 is `85a7c7d11b2b64b9754eeb5b2c30809f6b48b29892a54bca97c3d9123749a597`.
- Coverage is **not applicable**, with no percentage claimed. The independent actual-product [audit](records/root/coverage.json) finds zero declared executable methods and zero non-hidden portable-PDB sequence points for `XamlNodeType.cs`, with one matching source document. The [isolated source audit](records/strict-coverage.json) is supplementary evidence of the same declaration-only shape.
- The shared strict product build completed in 6.62 seconds with zero warnings/errors: [compressed build log](records/product-build/build.log.gz). Its [source manifest](records/product-build/sources-before.sha256) passes the [after check](records/product-build/sources-after-check.txt). The [isolated source build](records/strict-build.txt) and [metadata comparison](records/strict-metadata-comparison.diff) are supplementary evidence.

## Product identity and execution controls

The shared composed `System.Xaml.dll` includes other XAML foundation work; this slice does not attribute the entire assembly to the enum. The [verified input manifest](records/verified-input-sha256.txt) records the product, PDB, canonical reference, genuine oracle, and caller:

| Artifact | SHA-256 |
| --- | --- |
| Product DLL | `dc8708f2c1ea4ef6658edc2bbb450acb9f270a98b5b4718fa1aeafa9c3cb8aa7` |
| Product PDB | `d70b19bdb2d08e339fb1af9df8d06dc102df9c69a8b6f84c50044daea2019493` |

The independently verified shared actor MVID is `9078743d-bb70-4b6c-a3cd-54ed1a8be9bc`. The independent root [after check](records/root/inputs-after-check.txt) confirms unchanged actor DLL, PDB, and caller bytes. The probe loads the supplied assembly path and the reference-compiled caller into a dedicated assembly load context, verifies the selected assembly name is `System.Xaml`, and runs with `COMPlus_ReadyToRun=0` for the genuine managed oracle and product comparisons. Its name check is not an independent runtime MVID assertion.

## Harness

`Metadata` reads the enum's public metadata without executing the product. `Caller` compiles consumer operations against the canonical reference; `Probe` runs that unchanged caller against the selected implementation. `Audit` reads assembly metadata and the supplied portable PDB to determine whether executable enum methods or source points exist. `Strict` compiles the enum source in isolation. `run.sh` accepts an already-built product DLL and its portable PDB, builds the validation tools, compares metadata and observations, checks caller stability, and audits coverage applicability. Reproduction requires the repository's configured SDK/reference packs and genuine oracle assembly; the script does not build the product.
