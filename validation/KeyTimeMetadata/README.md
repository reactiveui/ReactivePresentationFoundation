# KeyTime canonical metadata gate

Large generated JSON records are retained as `.json.gz`. On a fresh checkout, first run the C# [evidence restore helper](../KeyTimeParity/Restore/Program.cs) from the repository root: `dotnet run --project validation/KeyTimeParity/Restore/Restore.csproj -c Release -- /workspace/ReactivePresentationFoundation`. It verifies every pinned decompressed hash and preserves existing bytes.

Isolated metadata-only gate for exactly three PresentationCore types and 30 declared public/protected rows: `System.Windows.Media.Animation.KeyTime` (20), `System.Windows.Media.Animation.KeyTimeType` (5), and `System.Windows.KeyTimeConverter` (5). No other family is in scope. The enum is Byte. The value has its IEquatable mapping and TypeConverterAttribute(Type); the converter is in System.Windows.

The authoritative contract is `validation/KeyTimeParity/DESIGN-HANDOFF.md` and its retained 10.0.13 records. This helper uses only public declarations and ECMA-335 metadata. It never executes reference assemblies or reads Microsoft IL, method bodies or private state. Canonical dependencies resolve exclusively from pinned 10.0.13 Desktop/Core reference packs. Candidate dependencies may resolve colocated assemblies.

From `/workspace/ReactivePresentationFoundation`:

```bash
/workspace/toolchains/dotnet/dotnet build validation/KeyTimeMetadata/Metadata.csproj --configuration Release --nologo -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet validation/KeyTimeMetadata/bin/Release/net10.0/Metadata.dll > /absolute/path/to/canonical-key-time.json
/workspace/toolchains/dotnet/dotnet validation/KeyTimeMetadata/bin/Release/net10.0/Metadata.dll /absolute/path/to/source/PresentationCore.dll > /absolute/path/to/source-key-time.json
/workspace/toolchains/dotnet/dotnet validation/KeyTimeMetadata/bin/Release/net10.0/Metadata.dll --compare-source /absolute/path/to/canonical-key-time.json /absolute/path/to/source-key-time.json
/workspace/toolchains/dotnet/dotnet validation/KeyTimeMetadata/bin/Release/net10.0/Metadata.dll /absolute/path/to/actual/PresentationCore.dll > /absolute/path/to/actual-key-time.json
/workspace/toolchains/dotnet/dotnet validation/KeyTimeMetadata/bin/Release/net10.0/Metadata.dll --compare /absolute/path/to/canonical-key-time.json /absolute/path/to/actual-key-time.json
```

`--compare` has no owner exemption, including actual same-name PresentationCore. `--compare-source` rewrites only a genuinely foreign declared assembly owner; same-name PresentationCore gets no exemption. Raw dependency AssemblyRefs are preserved. Coherent same-name version changes and raw AssemblyRef version mutations reject in both modes.

Exactly one immutable `--profile key-time` is available. Arbitrary types, scopes and broader profiles reject. Both scope copies must match the hard-coded SHA256, inventory, type count and member totals. Document validation enforces exact unique type identities, owner identities and per-type public/protected row counts. Serialization/identity/nullability/custom attributes/accessors, comparison/owner-boundary/normalization, and raw PE-signature/AssemblyRef/MethodImpl sections are cloned byte-for-byte from XamlXmlWriterMetadata. Separate supplementation records public PE ClassLayout and enum underlying identities. `ClassLayout.Size=1` is stripped reference metadata and provides no runtime size evidence; no product layout exemption is silently applied.

Independent C# reproduction (use a new output directory):

```bash
/workspace/toolchains/dotnet/dotnet build validation/KeyTimeMetadata/Verifier/Verifier.csproj --configuration Release --nologo -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet validation/KeyTimeMetadata/Verifier/bin/Release/net10.0/Verifier.dll validation/KeyTimeMetadata/records-root-fresh
```

The verifier re-extracts byte-identical canonical JSON, self-compares, independently invokes eight inherited negative fixtures, checks the source owner boundary, and adds eight KeyTime controls: enum underlying type, public layout, parameter name, nullability, attribute constructor identity, enum constant, missing member and duplicate type substitution. It also rejects five unsupported argument forms, verifies preserved engine sections, and compares historical guarded-file hashes including the preceding gate's inherited guards. Evidence is retained in `records-v151/independent-csharp-final5`; earlier incomplete verifier attempts are retained as development evidence only.

Scope SHA256: `f2d5d3e505ceca158ad0f6752b795067345d271272fb833ba6302cb857c6566f`.
Reference PresentationCore SHA256: `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`.

Acceptance remains **HOLD**. These records establish canonical metadata and comparator controls only. No real-source or actual product DLL has been accepted. Product builds, runtime execution and whole-file coverage for new executable product code remain separate root work. All 254 genuine runtime attempts in KeyTimeParity remain native-blocked; no runtime parity is claimed.

The historical before snapshot remains unchanged. A concurrently developed root-authorized `KeyTimeParity/ActualV152/Focused/Focused.csproj` file is explicitly excluded from the historical comparison in `concurrent-harness-boundary.json`. Its `Focused/Focused.csproj` changed during the verifier run. All earlier KeyTimeParity inputs and all inherited historical gate guards remain checked. That retained run excluded only that one new concurrent harness project file; the current two-file boundary is specified below.

Canonical JSON SHA256: `95efd6b4808e14432c2c0d3c5ebcfbfdbc3d2608d24620f8d6b85124819c2b7c`.

Root's authorized assembly-ambiguity repair also changes the new concurrent `ActualV152/Focused/KeyTimeContracts.cs`. The current verifier therefore excludes exactly those two named new harness files (`Focused.csproj` and `KeyTimeContracts.cs`), preserving the original hash snapshot and checking every other captured historical file. No directory-wide or future-file exclusion applies. Root reproduction uses the fresh `records-root-v161` output directory.

Public-layout investigation: `records-v151/public-layout-evidence-actual-v161.json` independently records only public KeyTime TypeDef flags and PE ClassLayout for the pinned 10.0.13 reference, genuine 10.0.12 implementation, and actual v156 PresentationCore. Both implementations declare default layout (Size0, Packing0); the stripped reference declares Size1. Their public type flags match. These observations do not measure runtime instance size, inspect private fields, or establish behavior parity. The strict raw reference comparison remains unchanged and retains its layout failure. No blanket layout normalization or product storage change is authorized by this evidence.

Root authorized an explicit runtime-layout public-contract comparison. `RuntimeLayoutCompare` is a separate C# wrapper; the original gate engine and strict comparison are unchanged. It pins canonical bytes, receipt bytes, genuine implementation SHA/full assembly identity/MVID, public type flags and live public ClassLayout. It requires the actual declared owner to match fully, preserves the strict reference failure, substitutes only `KeyTime.publicLayout` in a separately labeled expected contract, then invokes the strong original comparator over all three types and 30 rows. It rejects candidate layout/packing/type-flag changes, unrelated parameter changes, altered runtime pin/receipt bytes and altered canonical bytes. This is an adjusted public-contract comparison, not a raw reference byte match or genuine runtime behavior observation.

```bash
/workspace/toolchains/dotnet/dotnet build validation/KeyTimeMetadata/RuntimeLayoutCompare/RuntimeLayoutCompare.csproj --configuration Release --nologo -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet validation/KeyTimeMetadata/RuntimeLayoutCompare/bin/Release/net10.0/RuntimeLayoutCompare.dll validation/KeyTimeMetadata/records-v151/canonical.json /absolute/path/to/actual-key-time.json validation/KeyTimeMetadata/records-v151/public-layout-evidence-actual-v161.json /absolute/path/to/fresh-runtime-layout-evidence
/workspace/toolchains/dotnet/dotnet validation/KeyTimeMetadata/RuntimeLayoutCompare/bin/Release/net10.0/RuntimeLayoutCompare.dll --controls validation/KeyTimeMetadata/records-v151/canonical.json /absolute/path/to/actual-key-time.json validation/KeyTimeMetadata/records-v151/public-layout-evidence-actual-v161.json /absolute/path/to/fresh-runtime-layout-controls
```

`records-runtime-layout-v162` was the first retained passing explicit comparison; the current root reproduction is in `records-root-runtime-layout-v164`. Its strict raw comparison still fails only for `KeyTime.publicLayout.IsDefault` and `KeyTime.publicLayout.Size` (reference `false/1`, actual `true/0`). Its explicit runtime-layout comparison passes with no remaining differences across all three types and 30 rows. Only that layout row is adjusted using the independently pinned genuine 10.0.12 public PE; all other rows and identities remain unchanged, and no owner exemption applies. The adjusted receipt retains the raw failure and is limited to public PE ClassLayout. The receipt SHA256 remains `e26af9bdff9028fe24046513afb1310c7c66a697c76a9fd7e2f87cf6263bb9f8`. Seven negative controls pass in `records-root-runtime-layout-controls-v164`. Default public PE Size 0 is not a runtime instance byte count. The metadata outcome complements the actual-v156 source-guided run and coverage documented in [the KeyTime guide](../../docs/key-time.md); all 254 genuine runtime behavior attempts remain native-blocked.
