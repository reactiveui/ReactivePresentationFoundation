# RibbonControlLength strict metadata V299 — PASS

Root completed strict metadata extraction and actual comparison in v327. All 30 declared member rows across the three scoped types match the pinned .NET 10.0.13 reference in both `--compare` and `--compare-source`, with no differences and no owner exemption. Canonical extraction is byte-identical across repeated runs. All 71 negative controls passed in both comparison modes. The actual extraction and both comparison receipts are retained in the [RibbonControlLength evidence bundle](../../docs/validation/ribbon-control-length-2026-10-17/README.md); helper reproduction receipts are under that bundle's `evidence/metadata-helper/`.

The separate V295 parity preparation owns the official-reference behavioral caller; this helper does not change it or create a Ribbon product project. The original preparation procedure is described below for provenance. Its prior HOLD/PENDING instructions are superseded by the recorded v327 results.

The immutable scope is exactly three types owned by `System.Windows.Controls.Ribbon`, with 30 declared public/protected member rows:

| Type in System.Windows.Controls.Ribbon | Rows | Frozen declaration composition |
| --- | ---: | --- |
| RibbonControlLength | 20 | 2 constructors, 12 methods including 6 getters, 6 properties |
| RibbonControlLengthConverter | 5 | 1 constructor, 4 override methods |
| RibbonControlLengthUnitType | 5 | `value__` plus Auto, Pixel, Item, Star |

These counts and shapes were read from the retained `validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl.gz`, SHA256 `ea36b6b98697215cf8974ef5f9cb226619b736bfba65139acb397ab0bc2c1022`. The source-inspection summary is retained in [records/frozen-declaration-inventory.json](records/frozen-declaration-inventory.json). The struct is mutable, sequential-layout, sealed, and based on `System.ValueType`; it implements `IEquatable<RibbonControlLength>`. The converter is an unsealed `TypeConverter` subclass. The enum uses `System.Int32` and has Auto=0, Pixel=1, Item=2, Star=3. No Ribbon UI control, resource, rendering, layout, or unrelated enum enters the scope.

Canonical reference: `validation/ApiBaselineV134/capture/references/System.Windows.Controls.Ribbon.dll`, Desktop 10.0.13, SHA256 `42a2ea8057eb03957bdc53fb12f9824a2570c55dbcf6111f37fb7dc4bbfab448`. The authoritative and copied scope files both have SHA256 `7ddd3df65f4920afc56badaa1bf0fd617b78df03bf1715fd7340c72fb7d35e48`. The helper checks both files, the exact ordered type identities, owner, per-type row counts, and total counts. There is no scope, type, owner, or alternate-profile option.

The serialization, normalization/diff, and PE raw-signature/interface-mapping sections are copied unchanged from `validation/VirtualizationCacheLengthMetadataV264/Program.cs`; static byte comparison of each section was performed during preparation. `--compare` and `--compare-source` both compare complete row metadata with **no owner exemptions**. Owner versions, tokens, cultures and flags remain significant, as do genuine raw AssemblyRef identities retained before resolution. Metadata covers layout/mutability attributes, generic shape, all constructor/parameter declarations, getter methods and property associations, equality/hash/string/operators, IEquatable mapping, the TypeConverter attribute, converter base/override flags and culture parameters, and enum shape/underlying type/literal values. It reads PE metadata tables through MetadataLoadContext and the metadata reader; it does not inspect IL or invoke the reference implementation.

The complete control inventory is [records/controls.inventory.json](records/controls.inventory.json): 71 negative fixtures, each checked in both modes by the generator and independently reinvoked by `--verify-preparation`. The retained v327 reproduction and control receipts record PASS for all 71 controls in both modes. Leaf mutations change exactly their intended path before comparison. Structural controls exercise missing/duplicate types and members; coherent owner-version and foreign-owner controls retain internal owner consistency. Raw-reference controls require genuine references from canonical JSON and have no synthetic fallback. The runner also checks three engine sections, two canonical extractions against the pinned hash, exact repeated bytes, both self-comparison modes, foreign owner rejection in both modes, 11 unsupported argument combinations, and expected-file hash rejection in both modes.

The following commands document the original root-owned preparation flow. They are retained for provenance; v327 execution and final results are already recorded in the evidence bundle above.

```sh
mkdir /workspace/ReactivePresentationFoundation/artifacts/ribbon-control-length-v299-root-001
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/RibbonControlLengthMetadataV299/Metadata.csproj -c Release > artifacts/ribbon-control-length-v299-root-001/build-before-pin.stdout 2> artifacts/ribbon-control-length-v299-root-001/build-before-pin.stderr
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/RibbonControlLengthMetadataV299/bin/Release/net10.0/Metadata.dll > artifacts/ribbon-control-length-v299-root-001/canonical.json 2> artifacts/ribbon-control-length-v299-root-001/canonical.stderr
sha256sum artifacts/ribbon-control-length-v299-root-001/canonical.json
jq '{format,profile,sha256,scopeSha256,declaredAssembly,types:[.rows[]|{type,owner,rows:([.constructors,.methods,.properties,.events,.fields]|map(length)|add)}]}' artifacts/ribbon-control-length-v299-root-001/canonical.json
```

The original preparation flow inspected exit statuses, stderr, all three declared rows and raw identities, then pinned the canonical JSON SHA256. These historical commands show that sequence; they are not a pending task:

```sh
ribbon_v299_canonical_sha256=$(sha256sum artifacts/ribbon-control-length-v299-root-001/canonical.json | cut -d ' ' -f 1)
sed -i "s/CanonicalJsonHash = \"PENDING\"/CanonicalJsonHash = \"$ribbon_v299_canonical_sha256\"/" validation/RibbonControlLengthMetadataV299/Program.cs
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build validation/RibbonControlLengthMetadataV299/Metadata.csproj -c Release > artifacts/ribbon-control-length-v299-root-001/build-after-pin.stdout 2> artifacts/ribbon-control-length-v299-root-001/build-after-pin.stderr
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/RibbonControlLengthMetadataV299/bin/Release/net10.0/Metadata.dll --verify-preparation /workspace/ReactivePresentationFoundation/artifacts/ribbon-control-length-v299-root-001/reproduction > artifacts/ribbon-control-length-v299-root-001/verify.stdout 2> artifacts/ribbon-control-length-v299-root-001/verify.stderr
```

`--verify-preparation` requires a nonexistent destination. It retains stdout/stderr per invocation, engine hashes, the compiled control list, exact expected exit statuses, control receipts and a reproduction receipt. The v327 reproduction and control receipts record the successful run. The pre-actor preparation helper by itself does not establish Ribbon runtime behavior or coverage.

These command forms document the earlier actual extraction and comparison procedure, substituting the recorded actor path:

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/RibbonControlLengthMetadataV299/bin/Release/net10.0/Metadata.dll /absolute/path/to/actual/System.Windows.Controls.Ribbon.dll > artifacts/ribbon-control-length-v299-root-001/actual.json 2> artifacts/ribbon-control-length-v299-root-001/actual.stderr
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/RibbonControlLengthMetadataV299/bin/Release/net10.0/Metadata.dll --compare artifacts/ribbon-control-length-v299-root-001/canonical.json artifacts/ribbon-control-length-v299-root-001/actual.json
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/RibbonControlLengthMetadataV299/bin/Release/net10.0/Metadata.dll --compare-source artifacts/ribbon-control-length-v299-root-001/canonical.json artifacts/ribbon-control-length-v299-root-001/actual.json
```

The actual metadata comparison passed in both modes against the v327 actor. Metadata comparison does not establish behavior, `InstanceDescriptor` invocation, runtime coverage, package/all-TFM/Windows-runtime acceptance, clean-main provenance, or full Ribbon support; the actual behavior and scoped coverage results are recorded separately in the linked v327 evidence bundle. This result is limited to the three listed public contracts.
