# Int32Collection strict metadata V309 — FAIL / HOLD

## Latest verified repair result (2026-10-17)

The subsequent narrow source repair built successfully with zero warnings/errors. Its actual-body proof preserved all 52 methods byte-for-byte and semantically, with one explicit `IFormattable.ToString` parameter rename and two `NullableAttribute(1)`-only return Param row removals. Both strict metadata modes still fail, with exactly 54 raw/resolved `System.Windows.Freezable` owner identity leaves (`WindowsBase` canonical versus unsigned `RPF.WindowsBase` actual); no owner exception was added. Root's initial 182-difference receipt below is historical evidence from the earlier actor, not the latest result. See the [curated repair report](../../docs/validation/int32-collection-metadata-repair-2026-10-17/README.md) and its retained V345/V358 receipts.

Root executed the repaired helper against the actual after actor at `/workspace/scratch/int32-parameters-v322/actor`. The strict net10 product build passed with 0 warnings and errors. The after assembly has the ten canonical parameter names, and the V314 actual-body proof passed. However, both strict metadata modes remain **FAIL**: `--compare` and `--compare-source` each report 182 differences with no owner exemption. The parent still has attribute/nullability differences and a physical Freezable owner mismatch (`RPF.WindowsBase` versus canonical `WindowsBase`); see the complete [actual extraction and comparison receipts](../../artifacts/int32-parameters-v322/actual-after.json) and [parameter evidence bundle](../../docs/validation/int32-collection-parameters-2026-10-17/README.md). Before the rename the corresponding modes had 198 differences. The reduction is not acceptance or an owner waiver. Genuine collection runtime parity remains blocked by Linux native DirectWrite dependencies. Existing converter acceptance is unchanged.

## Preparation record

The following preparation details record the helper's scope and historical execution plan. Root has since run the helper; the result above supersedes source-only and pending-execution statements below.

Source-only preparation. The preparing agent performed file inspection and source preparation only: no build, PE metadata extraction, control execution, test run, Git operation, product edit, or actual acceptance. `CanonicalJsonHash` remains deliberately `PENDING`. All execution and acceptance remain root-owned.

The immutable scope contains exactly two `PresentationCore` types and 31 declared public/protected member rows:

| Type | Rows | Frozen declaration composition |
| --- | ---: | --- |
| System.Windows.Media.Int32Collection | 27 | 3 constructors, 22 methods including 3 accessors, 2 properties |
| System.Windows.Media.Int32Collection+Enumerator | 4 | 3 methods including Current getter, 1 property |

The counts, complete signatures, parameters, flags, interfaces and bases were inspected in retained `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl.gz`, SHA256 `ea36b6b98697215cf8974ef5f9cb226619b736bfba65139acb397ab0bc2c1022`. The selected declaration inventory is retained in [records/frozen-declaration-inventory.json](records/frozen-declaration-inventory.json). The parent is public, sealed, before-field-init and based on `System.Windows.Freezable`; it implements generic and nongeneric collection contracts and IFormattable. Enumerator is nested-public, sequential-layout, sealed, before-field-init and based on `System.ValueType`; it implements IEnumerator, IEnumerator<Int32> and IDisposable. Explicit private interface methods and mapping contracts are serialized in addition to the 31 declared public/protected rows. No converter, serializer, adjacent collection, geometry type, or new method is added to this cohort.

Canonical reference: `validation/ApiBaselineV134/capture/references/PresentationCore.dll`, Desktop 10.0.13, SHA256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`. The authoritative and copied scope files both have SHA256 `117ea2b9cd4c5d82fc6912cf8855773435f02d8484059c38f17f358717641c8c`. Both copies, exact ordered type identities, owner and all per-type/total counts are checked. There is no alternate type, owner or scope selector.

The original serialization, normalization/diff, and PE raw-signature/interface-mapping sections were copied unchanged from `validation/VirtualizationCacheLengthMetadataV264/Program.cs`. Root then reported an initial build PASS followed by canonical extraction failure: a MemberRef signature containing `!0` was decoded against nongeneric Int32Collection, producing an out-of-range generic argument access. The repaired mapping engine is explicitly versioned **`v315-declaring-type-context`**; it is not byte-identical to V264. Serialization and normalization/diff remain byte-identical. Both `--compare` and `--compare-source` retain strict complete metadata comparison with **no owner exemptions**. Owner versions, tokens, cultures and flags remain significant, as do raw AssemblyRef identities retained before resolution. The helper covers parent and nested flags, bases, interfaces, generic shape, attributes including the canonical TypeConverter and ValueSerializer attributes, constructors, complete method/return/parameter declarations, property accessors and index parameters, explicit methods and interface mappings, raw signatures and raw reference ownership. It reads PE metadata tables through MetadataLoadContext and the metadata reader; it neither reads IL bodies nor executes the reference implementation.

The V315 repair first decodes a MemberRef parent TypeSpec in the calling type context, then decodes the member signature with the resulting declaring interface’s actual arguments. Thus `IEnumerable<Int32>.GetEnumerator` binds `!0` to the complete Int32 identity inside `IEnumerator<Int32>`. Raw decoding carries the decoded argument nodes and their reference identities through substitution. Open named parents bind their own generic parameters, method generic parameters identify their actual declaring type, and invalid argument indices fail closed. No mapping is omitted and no generic placeholder or owner normalization is introduced.

[The source review](records/mapping-context-v315.source-review.json) records original and repaired section hashes. [The exact patch](records/mapping-context-v315.patch.json) contains the complete old/new anchored mapping section, pinned by SHA256 `f71e066a52e823ad661016a038fb2454651f9f8d4ae64f04099ea61e58f6eecf`. Full original source snapshots are retained as [trusted V264](records/Program.trusted-v264.cs.txt) and [V309 before repair](records/Program.before-mapping-context-v315.cs.txt), with compiled hash pins. `--verify-preparation` checks those pins, the live V264 source pin, equality of the original three sections, equality of the current two unchanged sections, and exact old/new patch content plus the repaired mapping-section pin. The changed section SHA256 is `a176dd4a5277dd9887d450e4f0ef2549d6feae2bb6959b295bb351dad6d0f019`. Only root’s later canonical JSON pin is expected to change in Program.cs.

The twenty added negative fixtures independently mutate closed ICollection/ IEnumerable/ IEnumerator Int32 arguments in resolved interfaces, raw interfaces and declaring mappings; resolved declaring-interface definition and assembly version; raw MemberRef declaring and return arguments; and all seven retained raw reference identity fields on that generic declaring interface. Canonical preconditions require actual closed Int32 nodes, a genuine IEnumerable MethodImpl, exact declaring/return argument substitution and genuine raw AssemblyRef identities. All 89 fixtures retain independent reinvocation in both comparison modes. These controls have been prepared but not executed by the repairing agent.

Root's prior actual inventory reports all 31 SDK rows present, with exactly ten strict debts confined to parameter names. That earlier parameter-only inventory is not a complete current acceptance result: root’s Stage A also reports a real Freezable assembly-owner debt. That debt remains visible and unwaived in both comparison modes; this repair does not exempt or rewrite its identity. This preparation does not rerun or independently accept either comparison. All four Enumerator rows were reported matching, and no new methods are needed. The ten independently prepared canonical-to-legacy reversion controls are:

| Member | Canonical parameter | Reversion |
| --- | --- | --- |
| Add, Contains, IndexOf, Remove | value, first parameter | item; one control per member |
| Insert | value, second parameter | item |
| CopyTo | index, second parameter | arrayIndex |
| CloneCore, CloneCurrentValueCore, GetAsFrozenCore, GetCurrentValueAsFrozenCore | source, first parameter | sourceFreezable; one control per member |

The complete prepared inventory is [records/controls.inventory.json](records/controls.inventory.json): 89 negative fixtures (all original 69 plus 20 V315 controls), each checked in both modes by the generator and independently reinvoked by `--verify-preparation`. Leaf mutations must change exactly the intended path before comparison. Structural controls exercise missing/duplicate parent and nested rows and members; coherent owner controls preserve internal identity consistency while changing version, token, culture or flags. Raw-reference controls require genuine canonical references with no synthetic fallback. The runner also checks both unchanged trusted engine sections and the exact pinned V315 mapping patch against the retained original source, two canonical extractions against the pinned hash, repeated exact bytes, both self-comparison modes, foreign owner rejection in both modes, 11 unsupported selector/arity combinations, and expected-file hash rejection in both modes. These are prepared operations, with no passing execution result claimed.

The repaired source has not been built or extracted by the preparing agent. The failed initial canonical output must not be pinned. Root must execute the following from `/workspace/ReactivePresentationFoundation`. Use this fresh directory or another unused absolute directory consistently. These commands have not been run during this preparation:

```sh
mkdir /workspace/ReactivePresentationFoundation/artifacts/int32-collection-v309-root-001
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/Int32CollectionMetadataV309/Metadata.csproj -c Release > artifacts/int32-collection-v309-root-001/build-before-pin.stdout 2> artifacts/int32-collection-v309-root-001/build-before-pin.stderr
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionMetadataV309/bin/Release/net10.0/Metadata.dll > artifacts/int32-collection-v309-root-001/canonical.json 2> artifacts/int32-collection-v309-root-001/canonical.stderr
sha256sum artifacts/int32-collection-v309-root-001/canonical.json
jq '{format,profile,sha256,scopeSha256,declaredAssembly,types:[.rows[]|{type,owner,rows:([.constructors,.methods,.properties,.events,.fields]|map(length)|add)}]}' artifacts/int32-collection-v309-root-001/canonical.json
```

Root must inspect exit statuses, stderr, both declared rows, the TypeConverter and ValueSerializer attributes, all ten canonical parameter names and genuine raw identities before pinning. Do not pin a partial or failed extraction. After inspection, replace only the `CanonicalJsonHash = "PENDING"` literal and rebuild:

```sh
int32_v309_canonical_sha256=$(sha256sum artifacts/int32-collection-v309-root-001/canonical.json | cut -d ' ' -f 1)
sed -i "s/CanonicalJsonHash = \"PENDING\"/CanonicalJsonHash = \"$int32_v309_canonical_sha256\"/" validation/Int32CollectionMetadataV309/Program.cs
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/Int32CollectionMetadataV309/Metadata.csproj -c Release > artifacts/int32-collection-v309-root-001/build-after-pin.stdout 2> artifacts/int32-collection-v309-root-001/build-after-pin.stderr
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionMetadataV309/bin/Release/net10.0/Metadata.dll --verify-preparation /workspace/ReactivePresentationFoundation/artifacts/int32-collection-v309-root-001/reproduction > artifacts/int32-collection-v309-root-001/verify.stdout 2> artifacts/int32-collection-v309-root-001/verify.stderr
```

`--verify-preparation` refuses execution while the JSON pin is `PENDING` and requires a nonexistent destination. It retains stdout/stderr per invocation, engine hashes, complete compiled control names, exact expected exit statuses, control receipts and a final reproduction receipt. A future successful `PASS` means helper preparation only. Build or control failure remains a blocker; source inspection establishes no passing execution result.

After root independently builds actual actors, use the following forms with each absolute actor path and separate actual output files. Root owns the metadata-only parameter renames, before/after actual method-body identity proof and named-argument caller. This preparation implements none of those steps:

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionMetadataV309/bin/Release/net10.0/Metadata.dll /absolute/path/to/actual/PresentationCore.dll > artifacts/int32-collection-v309-root-001/actual.json 2> artifacts/int32-collection-v309-root-001/actual.stderr
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionMetadataV309/bin/Release/net10.0/Metadata.dll --compare artifacts/int32-collection-v309-root-001/canonical.json artifacts/int32-collection-v309-root-001/actual.json
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionMetadataV309/bin/Release/net10.0/Metadata.dll --compare-source artifacts/int32-collection-v309-root-001/canonical.json artifacts/int32-collection-v309-root-001/actual.json
```

Genuine collection behavioral execution remains blocked by native dependencies on Linux. Metadata acceptance and a named-argument compile caller cannot establish runtime parity. This cohort claims no collection/converter behavior, Microsoft implementation execution, full collection support, package or all-TFM acceptance, Windows-runtime parity, coverage, or clean-main provenance. Existing converter/serializer evidence and guidance snapshots retain their own scope and provenance. All actual acceptance remains on HOLD pending root-owned evidence.
