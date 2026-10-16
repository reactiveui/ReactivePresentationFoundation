# XAML metadata attributes parity

This validation covers the public metadata and storage behavior of `NameScopePropertyAttribute`, `MarkupExtensionBracketCharactersAttribute`, `AcceptedMarkupExtensionExpressionTypeAttribute`, and `RootNamespaceAttribute`. It does not validate parser or compiler behavior.

## Evidence

The root-v34 run compares the complete public and protected metadata of all four actual `System.Xaml` types against the WindowsDesktop 10.0.13 reference assembly. The comparison passed. It checks constructor and property signatures, nullability metadata, type and member attributes, and `AttributeUsage` declarations, including explicitly encoded default-valued named arguments. The run used pinned actual DLLs and caller bytes; the records include paths, SHA-256 values, MVIDs, and restoration evidence.

The genuine public oracle contributes 297 observations from its pinned managed .NET 10.0.12 runtime DLL and caller. Those observations cover constructor storage and null/default inputs; string, type, and character values; mutation of `AcceptedMarkupExtensionExpressionTypeAttribute.Type`; selected equality, `Match`, `TypeId`, and default-attribute behavior; and representative CLR attribute retrieval, multiplicity, and inheritance. The runtime observations are behavioral evidence, distinct from the 10.0.13 reference metadata comparison.

The focused actual-product run passed both tests against the single pinned actual product `System.Xaml.dll`. Whole-file coverage of the four changed source files was 19/19 executable lines (100%), split 8 + 6 + 3 + 2; the files contain 0/0 branch points (N/A). The coverage gate passed its 98% minimum. This is source coverage for the selected files, not a measure of the full assembly.

Key records from the actual root-v34 run:

- [Full metadata comparison](records/root-v34/full-metadata-comparison.txt)
- [Canonical metadata rows](records/root-v34/metadata.json)
- [Genuine oracle identity and DLL pins](records/root-v34/genuine-runtime-identity.json)
- [All 297 genuine observations](records/root-v34/genuine-oracle.json)
- [Actual focused test result](records/root-v34/focused-test.txt)
- [Coverage gate](records/root-v34/coverage-gate.txt), [coverage receipt](records/root-v34/coverage-receipt.json), and compressed [Cobertura report](records/root-v34/coverage.cobertura.xml.gz)
- Compressed [root-v34 run log](records/root-v34/run.log.gz) and [observation copy](records/root-v34/observations.json.gz)
- [Actual runtime and caller manifest](records/root-v34/actual-manifest.json) and [restoration record](records/root-v34/actual-restoration.json)

Source freeze and source-only preflight checks are kept separate from the actual-root run records. The root-v34 source freeze is recorded in [source-freeze-check.txt](records/root-v34/source-freeze-check.txt); the worker-side source-only preflight evidence is under [records/worker](records/worker/). Neither is a substitute for the actual-product tests, metadata comparison, or genuine oracle evidence listed above.
