# Media enum declaration proof

This proof checks declaration-only coverage for the 20 media enums in the [media enum contract guide](../../docs/media-enum-contracts.md). It pins the exact scope file by SHA-256, requires 20 unique type names, matches the PE CodeView GUID, stamp, and age to the portable PDB identity, and counts each scoped type's MethodDef rows and source sequence points.

For the actual v156 candidate, the proof passed. Candidate MVID: `ca50accf-3127-40bb-9ff0-fdcf5b5a4398`. The portable PDB CodeView GUID is `ddf73daa-c0bb-4104-b0b7-fd0ca9e2ba19`; all 20 enum types have zero MethodDef rows and zero source sequence points in their declaration documents. The complete result is retained at [declaration-proof-v156.json](../MediaEnumContractsParity/records-root-v153/declaration-proof-v156.json).

Coverage for these declarations is **N/A** because there is no executable method body or source sequence point to cover. This proof does not claim 100% coverage and does not make a coverage statement about PresentationCore outside the scoped enum declarations. It establishes a structural limit for this exact candidate build only.

To reproduce against the strict-build candidate, build the proof helper and pass the PE and pinned scope paths:

```sh
/workspace/toolchains/dotnet/dotnet build validation/MediaEnumDeclarationProof/Proof.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/MediaEnumDeclarationProof/bin/Release/net10.0/Proof.dll /absolute/path/to/PresentationCore.dll validation/MediaEnumContractsParity/profiles/media-enums.scope.json
```
