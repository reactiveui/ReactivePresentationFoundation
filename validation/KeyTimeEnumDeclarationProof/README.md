# KeyTimeType declaration-only coverage proof

This helper proves the coverage exclusion for the declaration-only `System.Windows.Media.Animation.KeyTimeType` enum against an actual product PE and its matching portable PDB. It does not execute product behavior and does not inspect Microsoft runtime code.

The retained v160 proof uses the actual v156 `PresentationCore.dll` and PDB. It verifies the PE CodeView GUID, stamp, and age against the portable PDB identity, then finds the enum's MethodDef rows and sequence points attributed to `KeyTimeType.cs`. Both counts are zero. The result is `passed: true`; coverage is N/A for this enum alone. DLL SHA-256 is `5cb4931578792c69d9fb36f5d9302339b2540484c169b55fc7d855c750c33410`, PDB SHA-256 is `1ffe00f42447ebe44833732bbd1e3ed9650d904ff220aea8cb4bb0b20549daf0`, and the module MVID is `ca50accf-3127-40bb-9ff0-fdcf5b5a4398`.

The verifier source is [Program.cs](Program.cs), with the frozen one-type inventory in [key-time-type.scope.json](key-time-type.scope.json). It takes the actual DLL path and scope path as arguments. For example:

```bash
/workspace/toolchains/dotnet/dotnet build validation/KeyTimeEnumDeclarationProof/Proof.csproj --configuration Release --nologo -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet validation/KeyTimeEnumDeclarationProof/bin/Release/net10.0/Proof.dll /absolute/path/to/PresentationCore.dll validation/KeyTimeEnumDeclarationProof/key-time-type.scope.json
```

The retained result is [actual-v160/enum-declaration-proof.json](../KeyTimeParity/records/actual-v160/enum-declaration-proof.json). This declaration proof is separate from the behavior validation: all 254 genuine Windows Desktop 10.0.12 behavior attempts remain blocked during native module initialization on Linux.
