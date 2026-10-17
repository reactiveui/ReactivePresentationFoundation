# Media enum declaration parity

This validation records strict metadata parity for the 20 media-related PresentationCore enums documented in [the public contract guide](../../docs/media-enum-contracts.md). The pinned WindowsDesktop 10.0.13 reference scope contains 79 public field rows: 59 named constants and 20 underlying-value fields. The scoped enums all use `System.Int32`; only `BitmapCreateOptions` carries `System.FlagsAttribute`.

The actual v156 candidate comparison passed with no source-owner exemption. Its artifact is retained at `records-root-v153/actual-v156.json`, and the comparison result is `records-root-v153/actual-v156-comparison.json`. The strict Release build log is at `artifacts/media-keytime-composed-v156/pc-build.log` (42.56 seconds, zero warnings, zero errors). Source, dependency, input, and inventory guards passed, including verification that conditional analyzer suppressions are absent from Release metadata.

The canonical WindowsDesktop 10.0.13 reference extraction was reproduced byte for byte, and all 19 retained negative controls passed. These records establish declaration metadata parity; they do not execute Microsoft code and do not establish imaging or rendering behavior. Historical repository-wide API baseline totals are not recalculated by this cohort.

## Reproduction

From the repository root, build and run the metadata comparator against a candidate PresentationCore assembly:

```sh
/workspace/toolchains/dotnet/dotnet build validation/MediaEnumContractsParity/Metadata.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/MediaEnumContractsParity/bin/Release/net10.0/Metadata.dll --profile media-enums /absolute/path/to/PresentationCore.dll > /absolute/path/to/actual.json
/workspace/toolchains/dotnet/dotnet validation/MediaEnumContractsParity/bin/Release/net10.0/Metadata.dll --profile media-enums --compare validation/MediaEnumContractsParity/records/canonical-media-enums.json /absolute/path/to/actual.json
```

The retained v156 declaration proof is described in [MediaEnumDeclarationProof](../MediaEnumDeclarationProof/README.md). Coverage is N/A only for this cohort because the actual PE has no methods on the scoped enums and the matching PDB has no source sequence points for their declaration files.
