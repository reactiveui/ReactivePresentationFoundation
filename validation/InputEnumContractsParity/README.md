# Input enum metadata parity

This gate verifies the declarations of 21 `System.Windows.Input` enums in the produced `PresentationCore` assembly. The pinned WindowsDesktop 10.0.13 reference metadata contains exactly 21 types, 189 public field rows (168 named literals and 21 `value__` fields), and the produced assembly matches all of them. The comparison has no source-owner exemption. See [the public contract guide](../../docs/input-enum-contracts.md) for the enum names, values, and scope.

The actual Release assembly was checked with the strict PresentationCore v127 gate. It passed in 32.40 seconds with 0 warnings and 0 errors. The composed artifact is retained at `artifacts/input-enums-composed-v127`. The canonical comparison is `records-root-v127/comparison.json`; extracted metadata is `records-root-v127/actual.json`. All source, dependency, build-input, and inventory guards passed, and the conditional scoped `SuppressMessage` attributes are absent from Release metadata.

These declarations are deliberately covered as declarations only. The PE's CodeView GUID and stamp match the portable PDB identity, and its CodeView age is 1; the 21 enum types have zero method definitions and zero source sequence points. `records-root-v127/declaration-proof.json` records this proof for MVID `dae87b65-37f4-436c-b683-ea7df9dbeefb`. Coverage is therefore **N/A for this proven declaration-only cohort**. This makes no runtime, test, native input delivery, device, IME, or gesture behavior claim and does not establish a coverage percentage for the wider assembly.

The pinned canonical profile is limited to metadata in the WindowsDesktop 10.0.13 reference assembly. No Microsoft code was executed. The independently reproduced canonical comparison and its self-check plus 19 negative controls are retained under `records-root-v120`; historical broad baseline counts remain unchanged.

## Reproduce the metadata extraction

Run commands from the repository root:

```sh
/workspace/toolchains/dotnet/dotnet build validation/InputEnumContractsParity/Metadata.csproj -c Release --no-restore
/workspace/toolchains/dotnet/dotnet validation/InputEnumContractsParity/bin/Release/net10.0/Metadata.dll --profile input-enums
/workspace/toolchains/dotnet/dotnet validation/InputEnumContractsParity/bin/Release/net10.0/Metadata.dll --profile input-enums /absolute/path/to/actual/PresentationCore.dll > /absolute/path/to/new-actual.json
/workspace/toolchains/dotnet/dotnet validation/InputEnumContractsParity/bin/Release/net10.0/Metadata.dll --profile input-enums --compare validation/InputEnumContractsParity/records/canonical-input-enums.json /absolute/path/to/new-actual.json
```

The helper uses `MetadataLoadContext` and PE metadata tables. It records type and field identities, flags, underlying storage, literal constants, attributes, and signatures. It does not inspect method bodies or execute the reference assembly. The checked-in scope, type/count inventory, canonical PE, and expected JSON are hash-pinned. `--compare-source` permits a different source probe assembly name only; actual comparison does not exempt owner identity or assembly version.

To rerun the retained controls in a fresh destination:

```sh
/workspace/toolchains/dotnet/dotnet validation/InputEnumContractsParity/bin/Release/net10.0/Metadata.dll --profile input-enums --negative-fixtures validation/InputEnumContractsParity/records/canonical-input-enums.json /absolute/path/to/new-control-directory
```

The 19 controls mutate enum type or field metadata, values, row inventory, or scope provenance. Their exact mutations and hashes are listed in `records/negative-controls/control-receipt.json`. The separate source-owner boundary checks the narrow source-probe exemption and actual-comparison rejection.
