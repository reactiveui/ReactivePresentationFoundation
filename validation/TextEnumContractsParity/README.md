# Text and font enum declaration parity

This validation records strict metadata parity for the 20 PresentationCore text and font enums documented in [the public contract guide](../../docs/text-enum-contracts.md), against the pinned WindowsDesktop 10.0.13 reference. The immutable profile contains 125 public field rows: 105 named constants and 20 underlying-value fields. All underlying types are `System.Int32`. Only `StyleSimulations` and `TextFormatting.InvertAxes` carry `FlagsAttribute`; their named composites at value 3 are retained. `FontEmbeddingRight` has 13 ordinal literals and is not a flags enum.

The canonical records contain full assembly/type identity, underlying types, type/member flags, constants, attributes, raw signatures, and raw AssemblyRef scopes. The extractor uses MetadataLoadContext and PE metadata tables; it does not execute Microsoft code or inspect IL. The inherited strict comparator keeps actual ownership checks; only explicit --compare-source permits a foreign source assembly name.

The actual v189 candidate comparison passed with no source-owner exemption. Its metadata is retained at [actual-v189.json](records-root-v190/actual-v189.json), with the strict result at [actual-v189-comparison.json](records-root-v190/actual-v189-comparison.json). The composed candidate is under `artifacts/text-enums-composed-v189/actor`. Its strict Release PresentationCore build succeeded in 33.62 seconds with zero warnings and zero errors. Source, dependency, build-input, generated-source, and inventory guards passed. `TextMarkerStyle.Decimal` keeps its canonical name and its source-only conditional field suppression is absent from Release metadata. Historical baselines remain unchanged.

The root canonical reference re-extraction at [canonical.json](records-root-v190/canonical.json) reproduced the pinned canonical records byte for byte; all 19 retained negative controls passed, with results in [control-receipt.json](records-root-v190/negative/control-receipt.json). These checks establish declaration metadata parity, without a font-shaping, rendering, or text-layout behavior claim.

The [actual declaration proof](../TextEnumDeclarationProof/README.md) establishes coverage N/A only for this cohort: the paired actual PE/PDB has zero scoped MethodDef rows and zero source sequence points. This is not a claim of 100% runtime coverage or of coverage for PresentationCore as a whole.

The preparation records remain under `records/`: isolated metadata and inventory tools built with zero warnings/errors, canonical self-comparison and byte-for-byte repeat extraction passed, and all 19 preparation negative controls passed. `records/engine-preservation.json` records bytewise inherited extraction, normalization/diff, raw metadata reader sections, and Validate/Compare equality after the stated profile-string substitution. Reference zero-method/constructor counts are frozen in `records/scoped-reference-inventory.json`. The repeat JSON is gzip retained; restore it with `gzip -dc records/canonical-repeat.json.gz > /absolute/path/to/canonical-repeat.json` and compare its hash with `records/canonical-reproducibility.sha256`.

Run from /workspace/ReactivePresentationFoundation:

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/TextEnumContractsParity/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet validation/TextEnumContractsParity/bin/Release/net10.0/Metadata.dll --profile text-enums /absolute/path/to/PresentationCore.dll > /absolute/path/to/actual.json
/workspace/toolchains/dotnet/dotnet validation/TextEnumContractsParity/bin/Release/net10.0/Metadata.dll --profile text-enums --compare validation/TextEnumContractsParity/records/canonical-text-enums.json /absolute/path/to/actual.json
```

Generate the nineteen controls with `--profile text-enums --negative-fixtures validation/TextEnumContractsParity/records/canonical-text-enums.json /absolute/path/to/controls`. Controls retain gzip fixtures and JSON SHA256 values in control-receipt.json. Restore a fixture with `gzip -dc fixture.json.gz > /absolute/path/to/restored.json`, verify its receipt hash with sha256sum, then run the strict --compare command against it. Rejections are expected. The source-owner fixture additionally verifies that --compare-source alone grants the foreign-name boundary; the canonical hash-pin tamper control is checked in memory and its temporary JSON removed.
