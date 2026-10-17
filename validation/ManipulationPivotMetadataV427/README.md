# Manipulation pivot strict metadata V427 — SOURCE PREP/HOLD

Prepared source only. `CanonicalJsonHash` is **`PENDING`**. Root alone must build, extract and inspect canonical metadata, pin its SHA256, rebuild, execute preparation controls, extract the actual actor and compare. This preparation performed source edits, public frozen declaration inspection and static source hashing only. No builds, PE extraction, tests, controls, runtime probes, private IL/body inspection or Git operations were performed.

The immutable `manipulation-pivot` profile contains exactly three types in `System.Windows.Input.Manipulations` and **18 declared public/protected rows**, including property accessors:

| Type | Rows | Exact declared public shape |
| --- | ---: | --- |
| `ManipulationParameters2D` | 0 | Abstract class, `Public, Abstract, BeforeFieldInit`, base `System.Object`; no public/protected constructor |
| `ManipulationPivot2D` | 10 | Sealed class, `Public, Sealed, BeforeFieldInit`, same-owner base `ManipulationParameters2D`; one public parameterless constructor and read/write `Single` properties `X`, `Y`, `Radius` |
| `Manipulations2D` | 8 | `Public, Sealed` flags enum, base `System.Enum`; `Int32 value__` and seven literals |

The base's internal constructor is retained source guidance in V401; unchanged public metadata serialization proves the absence of any public/protected constructor, without inspecting internal/private bodies. The pivot constructor flags are `Public, HideBySig, SpecialName, RTSpecialName`; getters and setters are `Public, HideBySig, SpecialName`. Property flags are `None`; setter parameters are ordinary `Single value`, flags `None`, no defaults or attributes. Classes declare no interfaces, fields, events, explicit methods or mappings. The enum declares no methods, constructors, properties, events or interfaces. Reflection's inherited `System.Enum` interfaces and mappings remain present and compare strictly.

The enum's `value__` flags are exactly `Public, SpecialName, RTSpecialName`, with no constant; literal flags are exactly `Public, Static, Literal, HasDefault`, and literal field types identify the same-owner enum. Exact constants are `None=0`, `TranslateX=1`, `TranslateY=2`, `Translate=3`, `Scale=4`, `Rotate=8`, `All=15`. The extra extraction pass retains raw field-table flags and raw Constant type code `Int32` plus little-endian blobs `00000000`, `01000000`, `02000000`, `03000000`, `04000000`, `08000000`, `0F000000`. It runs outside all preserved trusted engine sections. `FlagsAttribute` and its raw constructor signature remain strict metadata, including any genuine owner/reference identities; no synthetic attribute or reference supplies canonical data.

The exact [declaration JSONL](records/frozen-declaration-inventory.jsonl) is a byte-identical copy of `validation/ManipulationPivotScopeV401/Guidance/reference-declarations.jsonl`, SHA256 `586a4eda33ce299780961ee9b6c1e7cbe202b1289075c96e4bfeae195adab309`. Independently selecting the three authoritative records from `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl` reproduces those exact bytes; the full source SHA256 is `200be3a753b892f2d26e75aaea8f3c5e2dc74af949e1c18acf464c99a1cc9407`. The runner checks both provenance paths. The declaration archive does not enumerate all attributes; root's pinned canonical PE extraction remains authoritative for complete metadata. The retained [MIT license](records/LICENSE.TXT) is copied unchanged from V401.

Canonical extraction defaults to **`/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Windows.Input.Manipulations.dll`**, official Desktop reference 10.0.13, PE SHA256 `fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55`. No candidate, runtime DLL or generated declaration supplies the pin. Owner identity is exactly `System.Windows.Input.Manipulations`, version `10.0.0.0`, neutral culture, ECMA token `b77a5c561934e089`, full key `00000000000000000400000000000000`, flags `PublicKey` (1), content type `Default` (0). Reference MVID is evidence only; it is not a candidate requirement. Both modes retain and compare complete row owners, full declared key, raw AssemblyRef identities, nullability, signatures, flags and attributes. They apply zero owner waivers or identity/signature/nullability rewrites; normalization only orders named collections before strict comparison.

The [trusted V399 snapshot](records/Program.trusted-v399.cs.txt) has SHA256 `eb7d68ce1e42598663cbfde2f938f7d331b8657fb0c62e254c3b835c545bb847`. All three current V399 engine sections—serialization, normalization/diff, PE signatures/interface mapping—remain byte-identical, including the declaring-type generic-context repair. [Preservation evidence](records/engine-preservation.source-review.json) records exact section hashes. The separate raw field enrichment only adds evidence; it does not replace or normalize trusted output.

The [379-control manifest](records/controls.inventory.json) is frozen and checked against the compiled inventory. Controls independently mutate every type's flags/base/arity/interfaces/mappings/attributes and missing/duplicate type; every type gets added public and protected constructor controls, including the abstract base and enum. Pivot controls cover missing/duplicate methods/properties, constructor metadata, each property/accessor/parameter/return signature and metadata, readonly presence, modifiers, nullability and setter `value`. Enum controls cover every field's name, type, flags, constant, modifiers, nullability, attributes and raw name/type/flags/constant/attribute constructors; each literal also independently changes raw constant type and blob. Separate controls remove or alter `FlagsAttribute` and its raw constructor. Owner name/version/token/culture/flags/content-type mutations coherently change every matching owner occurrence; full key and every raw AssemblyRef identity component receive independent controls.

Each saved mutation must actually change the canonical input, with every leaf difference confined to its exact target subtree or verified coherent owner paths. Generation must reject every control in both modes; the preparation runner independently invokes both modes again on every saved control. Structural type/member-count changes require exit 2, ordinary metadata differences exit 1. The runner also checks unchanged trusted source sections, immutable scope and declarations, two identical pinned canonical extractions, both-mode self comparison and foreign-owner rejection, eleven unsupported argument/selector forms, and both-mode expected-hash guards. None has been executed during this source preparation.

Root-owned reproduction, from `/workspace/ReactivePresentationFoundation`, checking each exit status before proceeding:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
pivot_metadata_capture=$(mktemp -d /workspace/scratch/manipulation-pivot-metadata-v427-XXXXXX)
dotnet build validation/ManipulationPivotMetadataV427/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$pivot_metadata_capture/build-initial.log" 2>&1
dotnet validation/ManipulationPivotMetadataV427/bin/Release/net10.0/Metadata.dll > "$pivot_metadata_capture/canonical.json" 2> "$pivot_metadata_capture/canonical.stderr"
sha256sum "$pivot_metadata_capture/canonical.json"
```

Inspect all exact owner/full-key/reference identities, 0/10/8 row counts, abstract base and absent public/protected base constructor, sealed pivot and exact accessors/parameters, enum flags/underlying field/literals/constants, full reflected and raw attributes including `FlagsAttribute`, nullability, inherited enum interfaces/mappings and raw signatures. Preserve original canonical output and provenance. Replace only `CanonicalJsonHash = "PENDING"` in `Program.cs` with its inspected SHA256, then:

```sh
dotnet build validation/ManipulationPivotMetadataV427/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$pivot_metadata_capture/build-pinned.log" 2>&1
dotnet validation/ManipulationPivotMetadataV427/bin/Release/net10.0/Metadata.dll --verify-preparation "$pivot_metadata_capture/reproduction" > "$pivot_metadata_capture/preparation.log" 2>&1
```

After preparation verification succeeds, extract an independently built actual actor and run both strict comparisons:

```sh
dotnet validation/ManipulationPivotMetadataV427/bin/Release/net10.0/Metadata.dll /absolute/fresh/actor/System.Windows.Input.Manipulations.dll > "$pivot_metadata_capture/actual.json" 2> "$pivot_metadata_capture/actual.stderr"
dotnet validation/ManipulationPivotMetadataV427/bin/Release/net10.0/Metadata.dll --compare "$pivot_metadata_capture/canonical.json" "$pivot_metadata_capture/actual.json" > "$pivot_metadata_capture/compare.json"
dotnet validation/ManipulationPivotMetadataV427/bin/Release/net10.0/Metadata.dll --compare-source "$pivot_metadata_capture/canonical.json" "$pivot_metadata_capture/actual.json" > "$pivot_metadata_capture/compare-source.json"
```

These commands are instructions, not claimed executions. Source preparation establishes no actual metadata acceptance, behavioral parity, processor integration, package delivery or coverage result.
