# Presentation enum contracts — actual v206 acceptance

The composed v206 PresentationCore candidate passes exact reference-metadata comparison for the 20 enums in [the frozen scope](profiles/next-enums-v201.scope.json): 90 public field rows, comprising 70 named constants and 20 `value__` fields. This actual-product result supersedes the preparation HOLD for this cohort. The frozen preparation files retain their original status and provenance. The [consumer contract guide](../../docs/presentation-enum-contracts.md) lists every literal and the behavior limits.

Nineteen enums use `System.Int32`; `System.Windows.Media.Animation.PathAnimationSource` uses `System.Byte`. `DragDropEffects` and `DragDropKeyStates` carry `FlagsAttribute`. `SizeToContent` and `TextTrimming` retain `LocalizabilityAttribute(LocalizationCategory.None, Readability = Readability.Unreadable)`. `DragDropEffects.Scroll` is `int.MinValue`, and `All = Scroll | Copy | Move` is `-2147483645`, excluding `Link`. No duplicate-value aliases occur in this cohort.

## Actual product evidence

The strict Release PresentationCore build passed with zero warnings and zero errors in 27.32 seconds. All 20 declarations now reside under `src/RPF.PresentationCore`, including their namespace directories. Narrow conditional analyzer suppressions retain canonical ABI spelling and signed-flag values and are absent from public Release metadata. The new `System.Windows.Diagnostics` namespace required globally qualifying 38 existing `System.Diagnostics.CodeAnalysis` attributes in six source files. That compile-only namespace fix changes no executable behavior.

| Evidence | Retained record |
| --- | --- |
| Strict Release build | [pc-build.log](records/product-build-v206/pc-build.log) |
| Source inventory and hashes before build | [source-files-before.txt](records/product-build-v206/source-files-before.txt), [sources-before.sha256](records/product-build-v206/sources-before.sha256) |
| Source guard after build | [sources-after-check.txt](records/product-build-v206/sources-after-check.txt) |
| Build-input hashes and guard | [inputs-before.sha256](records/product-build-v206/inputs-before.sha256), [inputs-after-check.txt](records/product-build-v206/inputs-after-check.txt) |
| Actor assembly hashes | [actor.sha256](records/product-build-v206/actor.sha256) |
| Actual extracted metadata | [metadata-actual.json](records/actual-v206/metadata-actual.json) |
| Exact comparison | [metadata-comparison.json](records/actual-v206/metadata-comparison.json) |
| Paired actual PE/PDB proof | [declaration-proof.json](records/actual-v206/declaration-proof.json) |
| Retained actual PE and portable PDB | [PresentationCore.dll.gz](records/product-build-v206/PresentationCore.dll.gz), [PresentationCore.pdb.gz](records/product-build-v206/PresentationCore.pdb.gz) |

The comparison reports `PASS`, `sourceDeclaredOwnerExempt: false`, and no differences. It compares full canonical rows, including exact assembly identities and versions, inherited enum interfaces and mappings, base and underlying types, field signatures, literal values, attributes, and custom-attribute constructors and blobs. The normal `--compare` preserves exact owner identity. The separately named `--compare-source` mode exists only for the foreign-source negative-control boundary and is not the actual-product acceptance mode.

| Actual candidate identity | Value |
| --- | --- |
| PresentationCore PE SHA-256 | `05092b0d918bf48c9cc39269b6cffa4a154a701811cf5e4a1af50948088440e0` |
| Portable PDB SHA-256 | `2e7f4a24c980646d3888e8b61cb976d7677f52315776eb088bf381f6f5505dd5` |
| MVID | `a5443bf3-b7c0-4356-86d6-83d9a65a7c64` |
| Portable PDB identity GUID | `0ee95727-5d06-4aa2-b714-a88734105ba7` |

Coverage is **N/A for these 20 declaration-only enums**. The actual PE has zero scoped MethodDef rows, and the matching portable PDB has zero scoped source sequence points. The proof checks CodeView GUID, stamp, and age 1; its document arrays report the source documents actually matched, with empty arrays preserved for declarations whose paths were not matched. Source provenance is separately guarded by the complete pre/post-build source receipts. This establishes no executable-coverage percentage and does not claim 100% runtime coverage. See [the proof README](DeclarationProof/README.md).

## Canonical reference and preparation provenance

Canonical input: `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll`.

| Frozen input | SHA-256 |
| --- | --- |
| Canonical PresentationCore PE | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| Exact scope, authoritative and copied | `1b43239d5e4f43be296a2b2da325628b65bc6ed2e8dcbbc0c7f6e3ecc49f3c0a` |
| Canonical JSON | `eb70d599314ac0eb4836fa56f8371a3dfbb04b6fb1dbf803de3ebeecf0928cf5` |

The [discovery record](records/discovery.json) inventories all 109 public canonical enum TypeDefs physically owned by PresentationCore and subtracts public declarations from all scanned `src` C# files and other Draft folders. It retains the original 22 missing enums, all scanned source paths and hashes, and the exclusion of existing text/media/input cohorts. `ApplicationGesture` (45 field rows) and `IsOffscreenBehavior` (5 field rows) remain deferred from this cohort. The 109-enum inventory is a discovery result, not an all-enum acceptance claim.

The isolated preparation extractor reproduced the [canonical JSON](records/canonical-next-enums-v201.json) byte for byte. The [self-comparison](records/self-comparison.json) passed without an owner exemption, and all 19 [negative controls](records/negative-controls.log) passed. The canonical tamper control rejects modified expected bytes even when both input documents match. This reference inspection executes no Microsoft code. No upstream network/source download was needed to choose declaration values.

The metadata engine inherits the complete TextEnumContractsParity implementation. The [engine preservation proof](records/engine-preservation.json) records bytewise equality for reflection extraction, normalization/diff/owner traversal, and the complete raw metadata `MappingReader` tail. Validate and Compare differ only by the explicit profile label. Both scope copies and the baked inventory are pinned. `ProductDraft` remains excluded from `Metadata.csproj`; actual acceptance uses the built product assembly.

## Reproduction and limits

Keep the candidate portable PDB beside its PE. From the repository root, build the helpers and run the exact profile, normal comparison, and paired proof:

```sh
/workspace/toolchains/dotnet/dotnet build validation/NextEnumContractsParityV201/Metadata.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/NextEnumContractsParityV201/bin/Release/net10.0/Metadata.dll --profile next-enums-v201 /absolute/actual/PresentationCore.dll > /absolute/output/actual.json
/workspace/toolchains/dotnet/dotnet validation/NextEnumContractsParityV201/bin/Release/net10.0/Metadata.dll --profile next-enums-v201 --compare validation/NextEnumContractsParityV201/records/canonical-next-enums-v201.json /absolute/output/actual.json > /absolute/output/comparison.json
/workspace/toolchains/dotnet/dotnet build validation/NextEnumContractsParityV201/DeclarationProof/Proof.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/NextEnumContractsParityV201/DeclarationProof/bin/Release/net10.0/Proof.dll /absolute/actual/PresentationCore.dll validation/NextEnumContractsParityV201/profiles/next-enums-v201.scope.json > /absolute/output/declaration-proof.json
```

These records establish enum declaration metadata parity for the retained v206 candidate. They do not establish drag/drop, gestures, native interop, ink recognition, rendering effects, imaging, animation, layout, or UI behavior, nor do they revise frozen repository-wide API baseline totals.
