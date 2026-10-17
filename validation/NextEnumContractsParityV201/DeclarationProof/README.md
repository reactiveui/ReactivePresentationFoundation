# Presentation enum declaration proof

This helper checks the exact 20-enum cohort in [the consumer guide](../../../docs/presentation-enum-contracts.md). It pins [the scope](../profiles/next-enums-v201.scope.json) by SHA-256, requires 20 unique type names, locates every scoped TypeDef in the actual PE, and counts their MethodDef rows. It matches the PE CodeView GUID and stamp to the portable PDB identity and requires CodeView age 1, then reports source sequence points for matched declaration documents.

The actual composed v206 candidate passed: all 20 enum TypeDefs have zero MethodDef rows and all scoped sequence-point counts are zero. The [retained proof](../records/actual-v206/declaration-proof.json) records MVID `a5443bf3-b7c0-4356-86d6-83d9a65a7c64`, portable PDB identity GUID `0ee95727-5d06-4aa2-b714-a88734105ba7`, and the PE/PDB SHA-256 values. Its document arrays identify the declaration documents the helper matched; empty arrays remain explicit for unmatched source paths. The complete source inventory and pre/post-build hash guards are retained separately in [the acceptance records](../README.md).

Coverage for these declarations is **N/A** because the actual scoped types contain no executable methods. The paired PDB supplies corroborating zero scoped sequence-point counts; this is not a claim that every declaration has a PDB document. The proof assigns no coverage percentage to PresentationCore as a whole and makes no 100% runtime-coverage claim. It does not establish behavior for drag/drop, gestures, native rendering, imaging, ink, effects, animation, layout, or text trimming.

To reproduce, keep the matching portable PDB beside the candidate PE, then run from the repository root:

```sh
/workspace/toolchains/dotnet/dotnet build validation/NextEnumContractsParityV201/DeclarationProof/Proof.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/NextEnumContractsParityV201/DeclarationProof/bin/Release/net10.0/Proof.dll /absolute/actual/PresentationCore.dll validation/NextEnumContractsParityV201/profiles/next-enums-v201.scope.json
```
