# Inertia behavior strict metadata V399 — SOURCE PREP/HOLD

Prepared source only. `CanonicalJsonHash` is **`PENDING`**. Root alone must build, extract and inspect canonical metadata, pin its SHA256, rebuild, execute all controls, extract the actual actor, compare, test and perform Git operations. This preparation ran no builds, PE extraction, tests, controls, runtime code, private IL/body inspection or Git commands. Static source hashes and frozen public declaration inspection are the only verification performed.

The immutable `inertia-behaviors` profile contains exactly four types and **42 declared public/protected rows**, including property accessors:

| Type in `System.Windows.Input.Manipulations` | Rows | Shape |
| --- | ---: | --- |
| `InertiaParameters2D` | 0 | Public abstract class; base `System.Object`; internal constructor in retained source, no public/protected constructor |
| `InertiaExpansionBehavior2D` | 19 | Public sealed class; one public parameterless constructor, six read/write `float` properties |
| `InertiaRotationBehavior2D` | 10 | Public sealed class; one public parameterless constructor, three read/write `float` properties |
| `InertiaTranslationBehavior2D` | 13 | Public sealed class; one public parameterless constructor, four read/write `float` properties |

Every behavior derives from the scoped `InertiaParameters2D` in the same owner. All four have `BeforeFieldInit`, no interfaces or generic parameters, and no declared public/protected fields, events, explicit methods or interface mappings. Property flags are `None`; accessors are `Public, HideBySig, SpecialName`; constructors are `Public, HideBySig, SpecialName, RTSpecialName`. The only public parameters are ordinary setter parameters named **`value`**, type `System.Single`, flags `None`, without defaults, arrays or `params`.

| Type | Exact property names |
| --- | --- |
| Expansion | `DesiredDeceleration`, `DesiredExpansionX`, `DesiredExpansionY`, `InitialRadius`, `InitialVelocityX`, `InitialVelocityY` |
| Rotation | `DesiredDeceleration`, `DesiredRotation`, `InitialVelocity` |
| Translation | `DesiredDeceleration`, `DesiredDisplacement`, `InitialVelocityX`, `InitialVelocityY` |

The exact [frozen declaration inventory](records/frozen-declaration-inventory.jsonl) is copied byte-for-byte from `validation/ManipulationsCohortV371/Contract/deferred-inertia-reference.jsonl`, SHA256 `2844dfdc7e7577044c0fccbc1e84a2bf229ecf840f1d00fb00656624bd9cec14`. Selecting the same four records from `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl` reproduces those exact bytes. That full frozen input has SHA256 `200be3a753b892f2d26e75aaea8f3c5e2dc74af949e1c18acf464c99a1cc9407`. The original JSONL ordering (Expansion, Parameters, Rotation, Translation) is retained in the archive; the immutable extraction profile orders Parameters first. Declaration archives do not enumerate all custom attributes; the pinned canonical extraction remains authoritative for attributes and raw signatures.

The owner is `System.Windows.Input.Manipulations`, version `10.0.0.0`, neutral culture, ECMA public key token `b77a5c561934e089`, full key `00000000000000000400000000000000`, assembly flags PublicKey (1), content type Default (0). The copied [owner record](records/frozen-owner-reference.json) has SHA256 `8b02dc6318dc0d2711d5a449de2ac41fa7f0353a1300dffe31bdd64b60cfa555`. Its reference MVID is evidence only, never a required candidate MVID. Both modes retain and compare all row owner references and raw AssemblyRef identities, and explicitly compare the full owner public key. There are no owner exemptions or rewrites during comparison.

Canonical extraction defaults only to `validation/ApiBaselineV134/capture/references/System.Windows.Input.Manipulations.dll`, official Desktop reference **10.0.13**, PE SHA256 `fa0996b72be0c7f2359f4e44105cef4fc8254d65c1360bb9f53052440d5b9c55`. No runtime DLL, candidate, alternative reference or generated declaration may supply its pin. Extraction uses the unchanged resolver closure and reads public/protected PE metadata tables, raw signatures and attribute constructors. It executes no Microsoft implementation and reads no method bodies. Because internal/private constructors are outside the unchanged public serializer, the base's internal constructor is source guidance; absence of any public/protected constructor is the metadata gate.

All three trusted engine sections—serialization, normalization/diff, PE signatures/interface mapping—are byte-identical to **current** `validation/ManipulatorMetadataV375/Program.cs`. The entire original source is retained at [records/Program.trusted-v375.cs.txt](records/Program.trusted-v375.cs.txt), SHA256 `94494d02925f9883646ea9b779636e65fcdd6c07854626128f8d368cd1d78cab`. [The source review](records/engine-preservation.source-review.json) records exact section hashes. The declaring-type generic-context repair remains unchanged. Configuration, prerequisites, cohort controls and runner scope are adapted outside those sections. The full-key comparison already present in V375 is retained unchanged.

The [893 controls](records/controls.inventory.json) independently mutate every type's flags, base identity, arity, interfaces/mappings, attributes, missing/duplicate type and extra public/protected constructor; each behavior's constructor flags/calling convention/implementation/parameters/attributes and missing/duplicate members; every property and accessor name, float type, flags, associations, readonly presence, custom/return/parameter attributes, modifiers, defaults and setter `value`; raw call headers, returns, parameters, property signatures and custom-attribute constructors; and every genuine raw AssemblyRef identity component. Owner name, version, token, culture, flags and content-type controls coherently replace every matching row owner reference and the declared assembly; full-key mutation is independent. Synthetic negative attributes/interfaces/constructors are deliberate mutations, never canonical fallback data. Readonly controls invert presence on the actual canonical target rather than guessing it.

Each mutation must change canonical metadata, with every leaf difference constrained to the exact target subtree or checked coherent owner paths. Every saved control is rejected in both modes during generation, then independently reinvoked in both modes by the runner. Structural row/member count mutations require exit 2; ordinary metadata differences require exit 1. The runner also checks trusted source hashes and exact section equality, two identical pinned canonical extractions, both-mode self-comparison, both-mode foreign-owner rejection, eleven unsupported argument/selector forms and both-mode expected-hash guards. None of these controls has been executed during preparation.

Run root-owned commands from `/workspace/ReactivePresentationFoundation`, checking each exit status before the next command:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
inertia_metadata_capture=$(mktemp -d /workspace/scratch/inertia-metadata-v399-XXXXXX)
dotnet build validation/InertiaBehaviorMetadataV399/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$inertia_metadata_capture/build-initial.log" 2>&1
dotnet validation/InertiaBehaviorMetadataV399/bin/Release/net10.0/Metadata.dll > "$inertia_metadata_capture/canonical.json" 2> "$inertia_metadata_capture/canonical.stderr"
sha256sum "$inertia_metadata_capture/canonical.json"
```

Inspect owner/full key, all four exact type identities, base/flags and 0/19/10/13 rows, absent public/protected base constructor, behavior constructor flags, all property/accessor/return/parameter/custom attributes, setter `value` identities and raw references/signatures. Preserve the initial canonical output and provenance. Replace only `CanonicalJsonHash = "PENDING"` in `Program.cs` with the inspected JSON SHA256, then:

```sh
dotnet build validation/InertiaBehaviorMetadataV399/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$inertia_metadata_capture/build-pinned.log" 2>&1
dotnet validation/InertiaBehaviorMetadataV399/bin/Release/net10.0/Metadata.dll --verify-preparation "$inertia_metadata_capture/reproduction" > "$inertia_metadata_capture/preparation.log" 2>&1
```

After successful preparation verification, extract an independently built actual actor and invoke both strict comparison modes:

```sh
dotnet validation/InertiaBehaviorMetadataV399/bin/Release/net10.0/Metadata.dll /absolute/fresh/actor/System.Windows.Input.Manipulations.dll > "$inertia_metadata_capture/actual.json" 2> "$inertia_metadata_capture/actual.stderr"
dotnet validation/InertiaBehaviorMetadataV399/bin/Release/net10.0/Metadata.dll --compare "$inertia_metadata_capture/canonical.json" "$inertia_metadata_capture/actual.json" > "$inertia_metadata_capture/compare.json"
dotnet validation/InertiaBehaviorMetadataV399/bin/Release/net10.0/Metadata.dll --compare-source "$inertia_metadata_capture/canonical.json" "$inertia_metadata_capture/actual.json" > "$inertia_metadata_capture/compare-source.json"
```

These are reproduction instructions, not claimed executions. Source preparation establishes no actual metadata acceptance, runtime behavior, processor semantics, package delivery or coverage result.
