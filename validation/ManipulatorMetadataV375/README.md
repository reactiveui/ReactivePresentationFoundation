# Manipulator2D strict metadata V375 — root verified PASS

Root established canonical JSON SHA256 **`aa3e26eedf5578a35e1ae86e634febb6f6ac3af02e21386d72210f9e95438937`** from the official Desktop 10.0.13 reference, pinned it, and successfully executed the complete preparation runner. Both canonical extractions were byte-identical; all **91** saved negative controls were independently rejected in **both** strict modes, with self/owner/hash and eleven unsupported-argument checks passing. The independent net10.0 V382 actual product then passed `--compare` and `--compare-source`, with no owner exemption and the complete canonical ECMA owner key enforced. [The accepted contract record](../../docs/validation/manipulator2d-contract-2026-10-17/README.md) retains exact metadata, controls, original logs, product identity and separate genuine behavior/coverage evidence.

The preparation text below is historical: `PENDING` and no-execution statements describe the original preparation state. The original README/source bytes were archived before this status edit, and final pins are retained in the source capsule. Metadata acceptance is bounded to these fourteen rows; package delivery and broader assembly acceptance remain separate.

This is source preparation only. No helper build, PE extraction, comparison, control execution, product build, test or Git mutation was performed by its preparation agent. `CanonicalJsonHash` remains `PENDING`. Root must independently build, extract and inspect the official reference, pin its JSON hash, rebuild, and execute the preparation runner before claiming helper acceptance. No runtime or product acceptance follows from this folder.

The immutable scope is exactly `System.Windows.Input.Manipulations.Manipulator2D`: one constructor, ten methods including six accessors and two operators, and three properties, totaling **14 declared public rows**. Its owner is `System.Windows.Input.Manipulations`, version `10.0.0.0`, neutral culture, ECMA token `b77a5c561934e089`, full public key `00000000000000000400000000000000`. The canonical owner flags are PublicKey (1), content type Default (0). It is a mutable, non-readonly sequential sealed value type, with no interfaces, generic parameters, public fields, events, explicit methods or interface mappings. The exact constructor names are `id`, `x`, `y`; every setter parameter is named `value`. No array, `params`, optional or default parameter occurs in the scope.

The [frozen declaration row](records/frozen-declaration-inventory.jsonl) is copied exactly from `validation/ManipulationsCohortV371/Contract/manipulator2d-reference.jsonl`, SHA256 `00c0789a6b0b0588b22e66703485e0b9be2036d5f4789e78778031624d5eebd1`. The [frozen owner](records/frozen-owner-reference.json) is copied from the same cohort, SHA256 `8b02dc6318dc0d2711d5a449de2ac41fa7f0353a1300dffe31bdd64b60cfa555`. Both originals and copies are checked by the runner. Authoritative and copied scope files have SHA256 `c10b368d7ef53f3535974eeb155d7625cb6769853ab9ea2e2f644ecd659664a6`.

Canonical extraction uses only `validation/ApiBaselineV134/capture/references/System.Windows.Input.Manipulations.dll`, official reference 10.0.13, PE SHA256 `fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55`. No alternate reference or candidate output may provide the canonical pin.

The serializer, normalization/diff and PE-signature/interface-mapping sections are byte-identical to trusted current `validation/Int32CollectionMetadataV309/Program.cs`, including the V315 declaring-type generic-context repair. The full trusted snapshot, SHA256 `5d66432594aa52490c8d3a69b031cfb7393a39475863e764352a447dff4af5bb`, is retained in [records](records/Program.trusted-v309.cs.txt); [source review](records/engine-preservation.source-review.json) records the three section hashes. Source preparation cloned the existing TextBuffer V340 helper and adapted only configuration, validation, controls and runner. Reference resolution uses the unchanged reference-directory closure; it adds no special BCL references.

The complete serialization retains type/base/interface/generic identity, layout flags, all public/protected constructor/method/parameter/return metadata, names, modifiers, defaults, nullability, attributes, properties and accessor associations, fields/events, raw signatures and raw AssemblyRef identities before resolution. The unchanged serializer records owner tokens and flags; a top-level `declaredPublicKey` extraction and explicit comparison outside its preserved section additionally enforce the complete owner key. Both `--compare` and `--compare-source` require the same pinned canonical JSON and compare all rows without owner exemptions. Ordering normalization is limited to the unchanged trusted unordered collections. The helper inspects PE tables, never private IL or method bodies, and executes no Microsoft implementation.

The [91 prepared controls](records/controls.inventory.json) cover missing/duplicate members and types; flags, base type and arity; coherent owner name/version/token/culture/flags and full key; every raw AssemblyRef identity component; constructor parameter names, scalar/array shape, `params`, defaults and flags; methods, returns, operators and object Equals; property types, flags and associations; each getter/setter's flags and setter `value` name; readonly attributes independently on each getter, associated getter and setter; forbidden readonly struct and extra IEquatable/interface mappings; and raw signatures and attribute constructors. Added fixture attributes/interfaces are deliberate negative mutations, never inferred canonical fallback metadata. Readonly controls invert the actual canonical presence on their specific member. Canonical prerequisites verify the mutable struct, exact counts and parameter identities; they do not guess getter readonly attributes. Every mutation must change canonical metadata and remain inside its recorded exact target subtree, or the explicitly coherent owner paths. All leaf differences are retained.

The preparation runner is designed to verify the three trusted sections; extract canonical metadata twice with identical bytes and pinned SHA256; self-compare in both modes; generate and reject all 91 controls; independently invoke both modes for all 91 saved fixtures; reject a foreign owner in both modes; reject eleven unsupported selector/argument forms; and reject an unpinned expected document in both modes. Structural missing/duplicate controls require exit 2; ordinary differences require exit 1. A runner receipt is evidence only after root executes it successfully.

From `/workspace/ReactivePresentationFoundation`, root should check every exit status before continuing:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
manipulator_metadata_capture=$(mktemp -d /workspace/scratch/manipulator-metadata-v375-XXXXXX)
dotnet build validation/ManipulatorMetadataV375/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$manipulator_metadata_capture/build-initial.log" 2>&1
dotnet validation/ManipulatorMetadataV375/bin/Release/net10.0/Metadata.dll > "$manipulator_metadata_capture/canonical.json" 2> "$manipulator_metadata_capture/canonical.stderr"
sha256sum "$manipulator_metadata_capture/canonical.json"
```

Inspect the exact owner, full key, mutable non-readonly struct, 14 declarations, constructor/setter names, all attributes including getter readonly presence, and raw references/signatures. Replace only `CanonicalJsonHash = "PENDING"` with the independently inspected canonical file's SHA256 and rebuild. Preserve the initial canonical output and its provenance. Then:

```sh
dotnet build validation/ManipulatorMetadataV375/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$manipulator_metadata_capture/build-pinned.log" 2>&1
dotnet validation/ManipulatorMetadataV375/bin/Release/net10.0/Metadata.dll --verify-preparation "$manipulator_metadata_capture/reproduction" > "$manipulator_metadata_capture/preparation.log" 2>&1
```

Only after successful preparation verification should root extract an independently built actor DLL and compare it:

```sh
dotnet validation/ManipulatorMetadataV375/bin/Release/net10.0/Metadata.dll /absolute/fresh/actor/System.Windows.Input.Manipulations.dll > "$manipulator_metadata_capture/actual.json" 2> "$manipulator_metadata_capture/actual.stderr"
dotnet validation/ManipulatorMetadataV375/bin/Release/net10.0/Metadata.dll --compare "$manipulator_metadata_capture/canonical.json" "$manipulator_metadata_capture/actual.json" > "$manipulator_metadata_capture/compare.json"
dotnet validation/ManipulatorMetadataV375/bin/Release/net10.0/Metadata.dll --compare-source "$manipulator_metadata_capture/canonical.json" "$manipulator_metadata_capture/actual.json" > "$manipulator_metadata_capture/compare-source.json"
```

All commands above are root reproduction instructions, not claimed executions. Source preparation establishes neither actual metadata parity nor genuine runtime behavior.
