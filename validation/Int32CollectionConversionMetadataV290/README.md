# Int32 collection conversion strict metadata V290

Root-verified metadata acceptance (2026-10-17): canonical JSON is pinned to `e9367d59d6baac10c80a5c815474fcf0da1f0ac0def4c23f91a442b9eb734f1a`. Canonical extraction twice was byte identical; both strict self-comparison modes passed; all 51 scoped negative controls were independently rejected in both modes, five unsupported selectors and the expected-hash pin control passed. Actual PresentationCore v302 matches all ten declared member rows without owner exemptions. The [dated durable record](../../docs/validation/int32-collection-conversion-2026-10-17/README.md) retains original helper/control and actual comparison evidence. Genuine behavior remains HOLD; metadata acceptance does not establish behavior parity.

Historical preparation was source-only and did not itself build, extract, test, edit products/frozen artifacts or use Git. Its then-pending pin was resolved and rebuilt by root; `--verify-preparation` now has executed evidence. Recipes below retain the extraction/pinning sequence for provenance.

Immutable scope: exactly `System.Windows.Media.Int32CollectionConverter` (sealed, 5 declared public/protected member rows) and `System.Windows.Media.Converters.Int32CollectionValueSerializer` (unsealed, 5 rows), owned by `PresentationCore`. Both types have one public parameterless constructor and four public override methods. These counts and flags come from the retained V134 reference-declarations JSONL. The collection type and its parsing, formatting, mutation and enumeration members are outside this helper. The separate genuine oracle is `validation/Int32CollectionConversionParityV287`.

Canonical input: `validation/ApiBaselineV134/capture/references/PresentationCore.dll`, WindowsDesktop 10.0.13, PE SHA-256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`. Authoritative and copied scope SHA-256: `4f8e99a457ce34a36243f3f6b1561169a3cf36b4fa757feafb6f375c4d670ab1`. Canonical JSON SHA-256 is the accepted pin above.

The serialization, normalization/diff, and PE signatures/interface mapping sections are copied byte for byte from `validation/VirtualizationCacheLengthMetadataV264/Program.cs`. `--verify-preparation` checks those same three sections against V264. The helper reads metadata tables through MetadataLoadContext and PEReader, without Microsoft method execution or method body inspection. It retains type and member attributes, full assembly and owner identities, constructor flags, base type identities, sealed type flags, all override flags, parameter names/types/flags, returns, and genuine raw AssemblyRef signature identities. `--compare` and `--compare-source` are equally strict: neither has owner exemptions.

There are 51 scoped negative controls. They cover both type sealed flags and base identities, both constructors, all eight override methods, type attributes, culture/context/source/value/destination parameter metadata, return types/flags, raw parameter AssemblyRef owners, decoded return signature assembly owners, base AssemblyRef versions, arbitrary genuine reference version, coherent owner/version changes, missing/extra/duplicate types and missing/extra members. All scoped return types are primitive bool/object/string signatures; their raw decoder records the resolved primitive type assembly, so the return-owner controls mutate that real assembly identity rather than inventing a raw AssemblyRef. Each control records its exact mutation path; coherent owner changes and row shape controls intentionally change multiple paths. Control generation processes the complete inventory before reporting failures. Verification independently reinvokes every produced control in both modes, checks exact rejection exit codes, tests five unsupported scope selectors and rejects an unpinned expected file in both modes. Canonical extraction runs twice and must match the exact JSON pin, followed by self-comparison in both modes.

Run these root-owned commands from `/workspace/ReactivePresentationFoundation` to build only the helper, extract and pin canonical metadata, rebuild, then verify preparation. The first extraction is permitted while the pin is pending; comparison is fail closed. Choose a fresh verification directory if the shown one already exists.

```bash
cd /workspace/ReactivePresentationFoundation
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/Int32CollectionConversionMetadataV290/Metadata.csproj --disable-build-servers -m:1 -v:minimal
mkdir -p /tmp/int32-collection-conversion-v290
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionConversionMetadataV290/bin/Debug/net10.0/Metadata.dll > /tmp/int32-collection-conversion-v290/canonical.json
sha256sum /tmp/int32-collection-conversion-v290/canonical.json
# Set CanonicalJsonHash in Program.cs to the extracted SHA-256 before rebuilding.
# The accepted preparation pin is recorded in the dated receipt after root verification.
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/Int32CollectionConversionMetadataV290/Metadata.csproj --disable-build-servers -m:1 -v:minimal
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionConversionMetadataV290/bin/Debug/net10.0/Metadata.dll --verify-preparation /tmp/int32-collection-conversion-v290/verification
```

After root supplies a candidate assembly, these commands extract and compare its metadata. Source and actual assembly selection, product builds, focused tests, behavioral evidence and acceptance remain root-owned. Replace the candidate DLL path deliberately.

```bash
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionConversionMetadataV290/bin/Debug/net10.0/Metadata.dll /absolute/path/to/candidate/PresentationCore.dll > /tmp/int32-collection-conversion-v290/candidate.json
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionConversionMetadataV290/bin/Debug/net10.0/Metadata.dll --compare /tmp/int32-collection-conversion-v290/canonical.json /tmp/int32-collection-conversion-v290/candidate.json
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionConversionMetadataV290/bin/Debug/net10.0/Metadata.dll --compare-source /tmp/int32-collection-conversion-v290/canonical.json /tmp/int32-collection-conversion-v290/candidate.json
```
