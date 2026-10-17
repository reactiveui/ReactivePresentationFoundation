# Manipulations full strict metadata V463 — pinned canonical, actual acceptance pending

The canonical JSON is pinned in Program.cs at SHA256 `fe2e87970f45f16b0956601fff51a749374c85525af7e45404c68146d0c02af7`. Root V485 genuine reproduction passed: two byte-identical canonical extractions, strict self comparisons, 904 distinct negative mutations rejected in both modes, and independent saved-control verification (`/tmp/manipulations-full-v485/reproduction/reproduction-receipt.json`). This metadata evidence does not establish behavioral, package or integration acceptance.

The fresh actual-source net10.0 actor passes both strict modes for all 15 public types and 171 rows (`/tmp/manipulations-v643-net10.0-{compare,compare-source}.json`). net8.0, net9.0 and net11.0 retain FAIL outputs against the unchanged net10.0 canonical: each has 42 native BCL referenceAssembly.version differences, while names and counts match. No normalization or waiver applies; cross-framework exact net10.0 metadata is not claimed. Fresh actual-source behavior and coverage remain pending, and the accepted ledger remains 74 rows until separate acceptance of the additional 97.

The immutable `manipulations-full` profile covers **all 15 canonical public types and 171 declared public/protected rows**, counting accessor methods separately. Exact ordered JSONL records were selected unchanged from `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl.gz`, not regenerated from drafts. Its SHA256 is `ea36b6b98697215cf8974ef5f9cb226619b736bfba65139acb397ab0bc2c1022`; the selected records are `b6de85738c19ab0587f12a9aa468937079fdf94c8008ba9a538c39fb01b1ee9d`. The copied owner record retains its exact original bytes. Preparation verification checks the compressed archive hash and repeats the exact ordered selection.

| Type | Constructors | Methods | Properties | Events | Fields | Rows |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| InertiaExpansionBehavior2D | 1 | 12 | 6 | 0 | 0 | 19 |
| InertiaParameters2D | 0 | 0 | 0 | 0 | 0 | 0 |
| InertiaProcessor2D | 1 | 18 | 6 | 2 | 0 | 27 |
| InertiaRotationBehavior2D | 1 | 6 | 3 | 0 | 0 | 10 |
| InertiaTranslationBehavior2D | 1 | 8 | 4 | 0 | 0 | 13 |
| Manipulation2DCompletedEventArgs | 0 | 4 | 4 | 0 | 0 | 8 |
| Manipulation2DDeltaEventArgs | 0 | 5 | 5 | 0 | 0 | 10 |
| Manipulation2DStartedEventArgs | 0 | 2 | 2 | 0 | 0 | 4 |
| ManipulationDelta2D | 0 | 7 | 7 | 0 | 0 | 14 |
| ManipulationParameters2D | 0 | 0 | 0 | 0 | 0 | 0 |
| ManipulationPivot2D | 1 | 6 | 3 | 0 | 0 | 10 |
| ManipulationProcessor2D | 2 | 15 | 3 | 3 | 0 | 23 |
| ManipulationVelocities2D | 0 | 5 | 5 | 0 | 1 | 11 |
| Manipulations2D | 0 | 0 | 0 | 0 | 8 | 8 |
| Manipulator2D | 1 | 10 | 3 | 0 | 0 | 14 |

The profile pins every category count, including zero public/protected constructors on the abstract bases and five shared types. Extraction also checks the assembly's complete exported type set equals these 15 types, so extra public types cannot be hidden by selecting known rows. Complete methods, properties, fields, events, constructors, interfaces, explicit methods and interface mappings compare, including additional metadata within existing row counts.

The canonical source is Desktop reference **10.0.13**, `/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Windows.Input.Manipulations.dll`, PE SHA256 `fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55`. Owner identity is exactly `System.Windows.Input.Manipulations`, version `10.0.0.0`, neutral culture, token `b77a5c561934e089`, declared full ECMA key `00000000000000000400000000000000`, flags `PublicKey` (1), content type `Default` (0). MVID is provenance only. Both `--compare` and `--compare-source` compare full declared identity/key and every row/reference identity with **zero owner waivers** and zero identity/signature/nullability rewrites.

All three current V427 engine sections are byte-identical: public metadata serialization, normalization/diff, and the complete V315 PE signature/generic-context/interface mapping engine. The snapshot and static section hashes are retained in `records/`; preparation verification independently checks the current V427 source hash, exact source section equality and PE engine hash. It also preserves the V427 supplemental raw field extraction byte-identically. That pass applies to every accessible field, including enum `value__`, seven enum constants, and `ManipulationVelocities2D.Zero`: exact Field Attributes and raw Constant type-code/blob, with null meaning no Constant row. `Zero` must be `Public, Static, InitOnly`, reference-typed to the same-owner `ManipulationVelocities2D`, with no Constant row. No literal/default flags are invented.

The added pass reads only Event, MethodSemantics, MethodDef, Param, CustomAttribute and signature metadata. Each raw event retains name, exact handler signature and raw references, flags, raw custom-attribute constructors/blobs, add/remove/raise/other associations. Associated methods retain declaring identity, full raw signature/header/generic/required-parameter counts, flags, implementation flags, parameter sequence/name/flags and custom-attribute constructors/blobs. Trusted reflected events additionally retain full handler generic arguments, accessor associations, custom-attribute arguments, return/parameter defaults, modifiers and nullability.

`--review-canonical` checks the genuine extraction against all frozen type/member flags, parameter names/types/flags, return types, raw method signature headers/required/generic counts, raw event/field flags and exact raw Constant records. These values come from unchanged frozen declarations, not assumed compiler defaults. Complete annotations, references, interface mappings and nullability come from the canonical extraction itself and remain authoritative. The generated review report shows all five events' exact handler, add/remove annotations and raw associations, including actual `CompilerGeneratedAttribute` presence.

At source preparation, processor drafts used field-like auto events: V452 `InertiaProcessor2D.cs` lines 119/122 and V453 `ManipulationProcessor2D.cs` lines 219/233/238. This was a preparation-time risk, subsequently checked by full strict metadata comparison. If canonical add/remove `CompilerGeneratedAttribute` is absent, future draft changes should use private backing delegates and explicit add/remove accessors and then re-extract; do not waive or strip annotations in the comparator. V453 also implements internal `ManipulationSequence.ISettings`. The trusted engine deliberately retains complete interfaces/explicit methods/mappings; canonical extraction must establish whether those contracts are present. This source capsule does not assume absence, change drafts or read implementation bodies.

## Controls and efficient reuse

Root already verified V399's 893 controls and V427's 379 separately. They substantiate the unchanged serializer/normalizer/signature engine and the unchanged enum field supplement. V463 proves byte preservation instead of regenerating thousands of old scalar-property mutations. Existing metadata still compares in full; reuse does not remove any field, row or identity from comparison.

The immutable `Controls` source algorithm derives its actual values only from pinned canonical JSON. It covers every type's flags and missing/duplicate type records, full coherent owner identity mutations and full-key mutation, genuine raw AssemblyRef name/version/culture/token/flags/content-type/type-name mutations. Each of the seven newly covered profiles gets base/interfaces/explicit-method/mapping/generic/attribute and raw counterparts, each category's extra/missing member controls, and reference/property/accessor/nullability/modifier controls. Both processors get ordinary-method/parameter/raw-signature controls, including `IEnumerable<Manipulator2D>` generic parameter identity.

All five event contracts get independent malformed handler, event flags/annotations, add/remove/raise/other, association owner/absence, full accessor signature/return/value parameter/attributes/defaults/modifiers/nullability, static/specialname/HideBySig/public flags, raw method flags/signatures/parameter metadata/attributes and separate declared-method controls. `Zero` gets reflected/raw type, constant, attributes/modifiers/nullability and every distinct nonzero `FieldAttributes` flag mutation, including visibility, static, initonly, literal and HasDefault. These new paths require V463 controls; old V399/V427 controls do not substitute for them.

Fixtures must change the canonical input, stay inside exact intended paths, and reject in both strict modes. Category/type count changes must reject with exit 2; metadata differences with exit 1. Mutation scope and exact saved bytes are checked. The fixture receipt records the final canonical-derived names/count and paths. Both modes run directly inside the fixture-generation process; one separate `--verify-controls` process reconstructs the intended mutations, verifies every saved fixture and independently invokes both strict modes again. This retains independent saved-input verification without a process per mutation. Preparation also checks two byte-identical canonical extractions, both-mode self comparison, twelve unsupported argument/selector forms and both-mode expected-hash guards. Coherent foreign owner name/version mutations reject without owner exemptions.

Controls were not executed during source preparation. Root subsequently executed the V485 reproduction and all 904 controls in both modes, as recorded above.

## Root-owned reproduction recipe (historical initial pin step)

From `/workspace/ReactivePresentationFoundation`, check each exit status before continuing:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
full_metadata_capture=$(mktemp -d /workspace/scratch/manipulations-full-metadata-v463-XXXXXX)
dotnet build validation/ManipulationsFullMetadataV463/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$full_metadata_capture/build-initial.log" 2>&1
dotnet validation/ManipulationsFullMetadataV463/bin/Release/net10.0/Metadata.dll > "$full_metadata_capture/canonical.json" 2> "$full_metadata_capture/canonical.stderr"
dotnet validation/ManipulationsFullMetadataV463/bin/Release/net10.0/Metadata.dll --review-canonical "$full_metadata_capture/canonical.json" "$full_metadata_capture/canonical-full-review.json" > "$full_metadata_capture/review.stdout" 2> "$full_metadata_capture/review.stderr"
sha256sum "$full_metadata_capture/canonical.json"
```

Inspect exact all-15/category counts, full owner/key, raw references and generic identities, constructor absence/overloads, all event/accessor annotations and flags, reference-valued properties, complete interface/explicit-method/mapping metadata, enum flags/constants, readonly `Zero`, nullability/modifiers and raw signatures. Keep the original canonical output and review provenance. The initial root pin is already complete; preserve the current canonical hash. For reproduction, rebuild and verify:

```sh
dotnet build validation/ManipulationsFullMetadataV463/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$full_metadata_capture/build-pinned.log" 2>&1
dotnet validation/ManipulationsFullMetadataV463/bin/Release/net10.0/Metadata.dll --verify-preparation "$full_metadata_capture/reproduction" > "$full_metadata_capture/preparation.stdout" 2> "$full_metadata_capture/preparation.stderr"
```

After preparation passes, extract an independently built actual actor and run both strict comparisons:

```sh
dotnet validation/ManipulationsFullMetadataV463/bin/Release/net10.0/Metadata.dll /absolute/fresh/actor/System.Windows.Input.Manipulations.dll > "$full_metadata_capture/actual.json" 2> "$full_metadata_capture/actual.stderr"
dotnet validation/ManipulationsFullMetadataV463/bin/Release/net10.0/Metadata.dll --compare "$full_metadata_capture/canonical.json" "$full_metadata_capture/actual.json" > "$full_metadata_capture/compare.json"
dotnet validation/ManipulationsFullMetadataV463/bin/Release/net10.0/Metadata.dll --compare-source "$full_metadata_capture/canonical.json" "$full_metadata_capture/actual.json" > "$full_metadata_capture/compare-source.json"
```

The recipe documents reproduction. Executed V485 canonical/control receipts and V643 actual metadata outputs are identified above. Existing accepted 74 rows retain acceptance; the remaining 97 are now in actual source but await the separate actual-source acceptance decision.
