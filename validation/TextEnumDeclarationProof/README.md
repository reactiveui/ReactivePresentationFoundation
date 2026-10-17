# Text and font enum declaration proof

This proof checks declaration-only coverage for the 20 enums in [the text and font contract guide](../../docs/text-enum-contracts.md). It pins the exact scope file by SHA-256, requires 20 unique type names, matches the PE CodeView GUID and stamp to the portable PDB identity, requires CodeView age 1, and counts scoped MethodDef rows and source sequence points.

For the actual v189 candidate, the proof passed. Candidate MVID: `e27071ab-aa85-4553-8137-bd801c1af4e3`. The matching portable PDB identity GUID is `fb43951b-c8c9-4ac5-914b-b02c2aa5a8d4`. All 20 enum types have zero MethodDef rows, and their declaration documents have zero source sequence points. The result, including candidate PE/PDB hashes, is retained at [declaration-proof-v189.json](../TextEnumContractsParity/records-root-v190/declaration-proof-v189.json).

Coverage for these declarations is **N/A** because there is no scoped executable method or source sequence point to cover. This proof does not claim 100% runtime coverage or make a coverage statement about PresentationCore outside the scoped declarations. It establishes a structural limit for this exact candidate build only; it does not establish font shaping, rendering, or text-layout behavior.

To reproduce against a candidate, keep its matching portable PDB beside the PE, build the proof helper, and pass the PE and pinned scope paths from the repository root:

```sh
/workspace/toolchains/dotnet/dotnet build validation/TextEnumDeclarationProof/Proof.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/TextEnumDeclarationProof/bin/Release/net10.0/Proof.dll /absolute/path/to/PresentationCore.dll validation/TextEnumContractsParity/profiles/text-enums.scope.json
```
