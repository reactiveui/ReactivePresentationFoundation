# Text-buffer strict metadata V340 — verified helper and actual v367

Root independently built this helper, inspected and pinned the official reference extraction, reproduced all 82 negative controls in both strict modes, and compared the actual v367 product in both modes: PASS, no differences and no owner exemptions. Canonical JSON SHA256 is `232d48fb5d7b62bc37a7ca3bb11a8aed0af2bd3f6b9f18f0a2f5011c22735461`; `CanonicalJsonHash` contains that pin. This is metadata acceptance for the exact scope below. Genuine runtime behavior remains unavailable. The [durable report](../../docs/validation/text-buffer-contracts-2026-10-17/README.md) retains raw metadata, comparison receipts, helper outputs and blocked genuine envelopes.

The immutable PresentationCore scope is exactly four types and 32 declared public/protected member rows:

| Type | Rows | Composition |
| --- | ---: | --- |
| System.Windows.Media.TextFormatting.CharacterBufferReference | 8 | 3 constructors, 5 methods |
| System.Windows.Media.TextFormatting.CharacterBufferRange | 14 | 3 constructors, 8 methods, 3 properties |
| System.Windows.Media.TextFormatting.CultureSpecificCharacterBufferRange | 5 | 1 constructor, 2 methods, 2 properties |
| System.Windows.Media.TextFormatting.TextSpan`1 | 5 | 1 constructor, 2 methods, 2 properties |

The retained [frozen declarations](records/frozen-declaration-inventory.json) come from `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl.gz`, SHA256 `ea36b6b98697215cf8974ef5f9cb226619b736bfba65139acb397ab0bc2c1022`. TextSpan's metadata name includes its backtick arity; it has one invariant unconstrained parameter T. The two structs are sequential, sealed and based on ValueType, with self IEquatable interfaces. The other two classes derive from Object. There are no declared fields or events. Pointer constructors use Char*, and arrays, names, all overloads, readonly property accessors and operators remain in scope.

The canonical official 10.0.13 reference is `validation/ApiBaselineV134/capture/references/PresentationCore.dll`, SHA256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`. Authoritative and copied scope files are pinned to `2079eb671cdd0b08379ac55919ace5be0f347bf4d85dd20b540465891bce04b8`; exact ordered identities and all per-type/total counts are enforced.

The complete serialization, normalization/diff and PE-signature/interface-mapping sections are byte-identical to current `validation/Int32CollectionMetadataV309/Program.cs`, including its V315 declaring-type generic-context repair. [The full trusted snapshot](records/Program.trusted-v309.cs.txt), SHA256 `5d66432594aa52490c8d3a69b031cfb7393a39475863e764352a447dff4af5bb`, is retained and pinned along with the live source. [Section review](records/engine-preservation.source-review.json) records all three hashes. Mapping retains raw AssemblyRef names, versions, cultures, tokens, flags and content types before resolution. Neither comparison mode exempts or normalizes owner identities. Ordering normalization is limited to the unchanged trusted unordered metadata collections.

The serializer retains type/base/interface/generic identity, constructor/method/return/parameter flags, names, nullability, attributes, default values and modifiers, all field/property/event metadata, accessors, explicit interface methods, raw signatures and mappings. This reads PE tables through MetadataLoadContext and MetadataReader; it inspects no method bodies and executes no Microsoft implementation.

[82 negative fixtures](records/controls.inventory.json) cover each type's flags/base/arity and missing/duplicate members, missing/duplicate type rows, coherent owner version/token/culture/flags, all raw reference identity fields, constructor/calling convention/parameter/default/nullability, pointer element and pointer-to-byref corruption in resolved and raw signatures, array shape, method/operator/return/modifiers, properties/accessors/attributes, self IEquatable arguments/mapping, and open TextSpan T name/position/flags/constraints/owner/constructor/getter/property/raw contexts. The baseline itself must contain genuine canonical pointer constructors, nonnull attribute arguments, raw references, self-interface mappings and correctly owned open !0 nodes. Missing prerequisites abort; there is no guessed canonical fallback. The cohort declares no genuine byref parameter; its byref controls corrupt genuine canonical Char* nodes into byref nodes.

Each fixture changes its intended exact path (or the deliberately coherent owner paths), rejects in both modes, and was independently reinvoked by the runner. The retained `/workspace/scratch/text-buffer-metadata-v346-preparation/reproduction-receipt.json` reports PASS: two canonical extractions byte-identical to the pin, four types, 32 rows, all 82 controls independently rejected in both modes, eleven unsupported selectors, both expected-hash-pin controls and no owner exemptions. The runner also verifies the three trusted sections, both self modes and foreign owner rejection. Helper preparation alone supplies no runtime behavior claim; separate actual v367 extraction and comparisons supply the bounded actual metadata result.

Reproduce from `/workspace/ReactivePresentationFoundation` into a fresh destination. The canonical pin is already set; do not replace it from an actual product extraction. Check every exit status before advancing. These are reproduction commands, not another claimed run:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
text_buffer_metadata_capture=$(mktemp -d /workspace/scratch/text-buffer-metadata-reproduce-XXXXXX)
dotnet build validation/TextBufferMetadataV340/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$text_buffer_metadata_capture/build.log" 2>&1
dotnet validation/TextBufferMetadataV340/bin/Release/net10.0/Metadata.dll > "$text_buffer_metadata_capture/canonical.json" 2> "$text_buffer_metadata_capture/canonical.stderr"
sha256sum "$text_buffer_metadata_capture/canonical.json"
dotnet validation/TextBufferMetadataV340/bin/Release/net10.0/Metadata.dll --verify-preparation "$text_buffer_metadata_capture/reproduction" > "$text_buffer_metadata_capture/preparation.log" 2>&1
```

Inspect the hash against the pin above and the four exact identities with 8/14/5/5 declared member rows. An actual extraction must use a separately built actor as described in the [actual harness](../TextBufferActualV347/README.md). The captured actual DLL was `/workspace/scratch/text-buffer-v367/actor/PresentationCore.dll`. In a reproduction, substitute the fresh actor path:

```sh
dotnet validation/TextBufferMetadataV340/bin/Release/net10.0/Metadata.dll /absolute/fresh/actor/PresentationCore.dll > "$text_buffer_metadata_capture/actual.json" 2> "$text_buffer_metadata_capture/actual.stderr"
dotnet validation/TextBufferMetadataV340/bin/Release/net10.0/Metadata.dll --compare "$text_buffer_metadata_capture/canonical.json" "$text_buffer_metadata_capture/actual.json" > "$text_buffer_metadata_capture/compare.json"
dotnet validation/TextBufferMetadataV340/bin/Release/net10.0/Metadata.dll --compare-source "$text_buffer_metadata_capture/canonical.json" "$text_buffer_metadata_capture/actual.json" > "$text_buffer_metadata_capture/compare-source.json"
```

The v367 outputs are retained in the report's `evidence/product-v367/`. Both modes report `sourceDeclaredOwnerExempt: false` and an empty differences array. Missing types and assembly-owner differences remain blockers; the helper performs no relaxation for source builds. No runtime behavior, all-TFM metadata, package or complete TextFormatting acceptance follows from these metadata checks. Documentation curation changed no helper implementation or historical machine archive.
