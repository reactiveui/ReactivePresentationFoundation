# XamlDuplicateMemberException strong metadata preparation v199

The helper preparation and root's v200 actual strong metadata comparison pass. Root's later v203 actual execution also passes all 45 frozen-caller behavior rows and whole-file coverage (23/23 executable lines, 4/4 branches). See the [actual product validation record](../XamlDuplicateMemberParity/README.md) for the composed acceptance scope and evidence destinations. ReadyV197 reflection preflight lacks raw PE signatures and raw AssemblyRef flags; the actual strong comparison below supplies the metadata evidence.

This isolated helper owns exactly `System.Xaml.XamlDuplicateMemberException`: one type and 12 declared public/protected member rows (five constructors, five methods including four accessors, two properties). It clones the proven XML writer engine's serialization, normalization/diff, and PE signature/interface mapping sections byte for byte. Extraction reads metadata tables without method bodies or Microsoft code execution. Exact attributes, type/method/implementation flags, protected serialization constructor, override, parameter names/flags/defaults/modifiers, generic constraints, accessor associations, interfaces and raw signatures are compared. Raw AssemblyRef identities include version, token, culture, flags and content type. Neither comparison mode exempts source owners.

Canonical input is Microsoft Windows Desktop reference 10.0.13 `System.Xaml.dll`, SHA256 `84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f`. Scope and retained scope copy SHA256: `4d778a1cbe01cecd4ebfb38ac3f056cbc2f4048aa1a11be5782ea2bd3f62d0ba`. Expected JSON SHA256 is `9cab5a6c53101198ca993a0e14a2b7eadaafd44e0ce8f38cb343a559f19ae7cf`, pinned in Program.cs; a changed expected document is rejected.

Run from `/workspace/ReactivePresentationFoundation`:

```bash
source /workspace/setup/activate.sh
DOTNET_PROCESSOR_COUNT=2 dotnet build validation/XamlDuplicateMemberStrongMetadataV199/Metadata.csproj -c Release --nologo -m:1 -p:UseSharedCompilation=false --disable-build-servers
DOTNET_PROCESSOR_COUNT=2 dotnet validation/XamlDuplicateMemberStrongMetadataV199/bin/Release/net10.0/Metadata.dll --verify-preparation /absolute/new-preparation-directory
```

Preparation requires a nonexistent destination. It extracts canonical twice with byte/hash identity, compares both modes, verifies three byte-identical engine sections, runs all eight inherited controls plus exception controls (Serializable attribute and flag, Obsolete/nullable attributes, serialization constructor parameter, override flags, raw AssemblyRef token/culture/flags), independently reinvokes each mutation in both comparison modes, rejects foreign owners, unsupported scopes, and unpinned expectations. Controls are comparator mutations, not product or behavior evidence.

The retained run `records/preparation-v199-final/reproduction-receipt.json` passed canonical repeat extraction with byte/hash identity, all 17 controls in both modes and all three engine preservation checks. `records/helper-build-final.log` records zero warnings and errors. These records validate the helper and comparator; they do not establish product behavior. Root curates `records/evidence.sha256` separately, including explicit documentation changes.

Root's strict actual System.Xaml build v200 passed with zero warnings/errors. The [actual strong metadata comparison](../XamlDuplicateMemberParity/records/actual-v203/strong-metadata-comparison.json) returned `PASS` under `--compare`, `sourceDeclaredOwnerExempt` is `false`, and `differences` is empty. Root also independently repeated canonical extraction and reinvoked all 17 negative controls in both modes; its [retained receipt](../XamlDuplicateMemberParity/records/actual-v203/root-metadata-controls.json) reports PASS with no owner exemptions. These metadata results cover one type and 12 member rows; the separate v203 evidence supplies behavior and coverage. Original run paths remain recorded within the retained receipts.

To reproduce actual metadata acceptance, root runs these commands against a real product artifact with colocated dependencies. Use a fresh evidence destination and preserve failures:

```bash
export RPF_DUP_STRONG=/workspace/ReactivePresentationFoundation/validation/XamlDuplicateMemberStrongMetadataV199
export RPF_DUP_METADATA=/absolute/fresh/root-evidence
mkdir -p "$RPF_DUP_METADATA"
DOTNET_PROCESSOR_COUNT=2 dotnet "$RPF_DUP_STRONG/bin/Release/net10.0/Metadata.dll" /absolute/actual/System.Xaml.dll > "$RPF_DUP_METADATA/actual.json"
DOTNET_PROCESSOR_COUNT=2 dotnet "$RPF_DUP_STRONG/bin/Release/net10.0/Metadata.dll" --compare "$RPF_DUP_STRONG/records/canonical.json" "$RPF_DUP_METADATA/actual.json" > "$RPF_DUP_METADATA/actual-comparison.json"
```

For a root-built source artifact, use the same extraction and `--compare-source`; owner rules remain strict. Root separately owns the 45 frozen caller behavior cases, analyzer checks, whole-file line/branch coverage, and actual acceptance documentation. No product source, product tests, frozen callers or observation corpora are changed by this helper preparation. The helper and metadata PASS establish their scoped contract checks; the linked actual product record supplies the separate behavior, coverage and provenance evidence. Neither record establishes full XAML writer parity.
