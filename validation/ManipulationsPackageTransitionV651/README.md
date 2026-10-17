# V651 fresh package transition — verified bounded delivery

The [version-538 delivery record](../../docs/validation/manipulations-package-delivery-2026-10-17/README.md) records completed component verification and preserves failed orchestration/recovery history. The preparation text and command recipe below are historical instructions, not the current result. CLI pins now match the actual frozen producer collection.

No build, test, restore, Git, pack or package fetch was performed. Only this new directory was written. Root must compile and review before executing. Historical version-525 remains exclusively the 14-row Manipulator contract; it is not accepted as the promoted cohort feed. No shipping permission gate is added; main push is already authorized.

SDK is a wholesale V389 copy retaining its twelve actual restore/build/run/publish/run and forty-eight evaluation-only cases, isolated caches, source/PDB/runtime/package ownership/hash proofs and default build configuration. Changes expand package/runtime exported types to fifteen, ownership across all packages to fifteen, reject 515/525, and pin every current product C# document in each paired producer PDB. There are 22 current C# files: 21 promoted files plus original Manipulator2D. source.sha256 records them; Driver embeds the same independent hashes. Existing detailed Manipulator mutation/invalid-input assertions remain intact. Typed public checks add both processors, abstract parameter bases, settings, three behavior objects, pivot, five event contracts and shared delta/velocity values. Numeric callback rows are observations, never invented genuine goldens or net8/net9/net11 comparisons against net10 callers.

CLI is a wholesale V388 copy of the actual separately compiled CLI 50-case harness, with directory/tool imports adjusted for this nested location. Its unchanged old positive content requirement alone is insufficient: run the V550 full 15/171 archive guard and V463 full net10 metadata below against the SAME feed, alongside CLI dependency closure/identity/path negatives. The combined gates establish the new package scope. Preserve unfiltered failure/coverage/lineage/protocol results. Root must regenerate new CLI pins and reconcile selected ranges against the final tool diff. SDK and CLI copies retain historic internal V389/V388 identifiers for stable receipt and assembly protocols; they write new evidence paths.

Root must first freeze actual HEAD and whole source/native input SHA manifests, preserve previous feeds, and pack all exact 21 package IDs atomically at one root-chosen NEW version. Retain pack actor/source/PE/PDB provenance, aligned nuspec versions, all archive hashes and unchanged before/after HEAD/source/native manifests. The SDK producer manifest retains V389 schema (Source, SourceSha256, four Artifacts with TargetFramework, AssemblyPath, AssemblySha256, PdbSha256); all 22 PDB source documents are additionally mandatory. Supply actual root-built files, not extracted historical assets. V550 separately needs its Version/Artifacts schema. Both must identify the same four DLL hashes.

## Root commands (not executed)

All variables are mandatory absolute paths except version; root chooses them AFTER actual commit and pack. Check and retain every exit. Never continue a dependent step after failure. New work paths must not exist. SDK fallback remains /workspace/toolchains/nuget. Build normal configurations unchanged.

```bash
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo=/workspace/ReactivePresentationFoundation
h="$repo/validation/ManipulationsPackageTransitionV651"
: "${FEED:?fresh complete actual 21-package feed}"
: "${FEEDVERSION:?new common actual package version, never 515 or 525}"
: "${SDK_WORK:?fresh external SDK evidence path}"
: "${CLI_WORK:?fresh external CLI evidence path}"
: "${PRODUCER_MANIFEST:?actual four DLL/PDB manifest}"
: "${V550_PRODUCER:?actual four DLL structural manifest with same version}"
: "${EVIDENCE:?fresh external orchestration evidence path}"
mkdir "$EVIDENCE"
dotnet build "$h/SDK/Driver/Driver.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet "$h/SDK/Driver/bin/Release/net11.0/V389.Driver.dll" prepare "$repo" "$FEED" "$FEEDVERSION" "$SDK_WORK" "$PRODUCER_MANIFEST" /workspace/toolchains/nuget
dotnet "$h/SDK/Driver/bin/Release/net11.0/V389.Driver.dll" positive "$SDK_WORK"
dotnet "$h/SDK/Driver/bin/Release/net11.0/V389.Driver.dll" evaluate "$SDK_WORK"
dotnet "$h/SDK/Driver/bin/Release/net11.0/V389.Driver.dll" post "$SDK_WORK"
dotnet build "$h/CLI/Driver/Driver.csproj" -c Release
dotnet "$h/CLI/Driver/bin/Release/net11.0/Driver.dll" pin "$repo"
# Review new pins against final tool diff before proceeding.
dotnet build "$h/CLI/Actors/InspectPackages/InspectPackages.csproj" -c Release
dotnet build "$h/CLI/Actors/ReleaseCli/Release.csproj" -c Release
dotnet build "$h/CLI/Focused/Focused.csproj" -c Release
dotnet "$h/CLI/Driver/bin/Release/net11.0/Driver.dll" prepare "$repo" "$FEED" "$h/CLI/Actors/InspectPackages/bin/Release/net11.0/InspectPackages.dll" "$h/CLI/Actors/ReleaseCli/bin/Release/net11.0/Release.dll" "$CLI_WORK"
bash "$h/CLI/run-collection.sh" "$CLI_WORK/inputs.json" "$h/CLI/Focused/bin/Release/net11.0/Focused" "$CLI_WORK/results"
# Run post after collector exits, even on failure; retain that failure.
dotnet "$h/CLI/Driver/bin/Release/net11.0/Driver.dll" post "$CLI_WORK/inputs.json"
dotnet "$h/CLI/Driver/bin/Release/net11.0/Driver.dll" coverage-proof "$CLI_WORK/inputs.json" "$CLI_WORK/results/coverage.cobertura.xml" "$CLI_WORK/pdb-visible-lines.json"
dotnet build "$repo/validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj" -c Release
dotnet "$repo/validation/ChangedCodeCoverage/bin/Release/net10.0/ChangedCodeCoverage.dll" --source-root "$repo" --manifest "$h/CLI/changed-lines.json" --report "$CLI_WORK/results/coverage.cobertura.xml" --receipt "$CLI_WORK/changed-code-coverage.json"
dotnet build "$repo/validation/ManipulationsDeliveryScopeV550/Driver/Driver.csproj" -c Release
dotnet "$repo/validation/ManipulationsDeliveryScopeV550/Driver/bin/Release/net11.0/Driver.dll" "$FEED" "$V550_PRODUCER" "$EVIDENCE/full-archive.json"
```

Extract the EXACT fresh feed's net10 package entry to a new evidence directory, pin archive/entry SHA256 and compare extracted bytes with producer. Build existing V463, extract canonical and package PE, compare both strict modes unchanged. No current version-525 package is permitted as a substitute.

```bash
: "${PACKAGE_NET10_DLL:?absolute fresh extracted net10 package entry}"
metadata="$repo/validation/ManipulationsFullMetadataV463"
dotnet build "$metadata/Metadata.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet "$metadata/bin/Release/net10.0/Metadata.dll" > "$EVIDENCE/canonical.json"
dotnet "$metadata/bin/Release/net10.0/Metadata.dll" "$PACKAGE_NET10_DLL" > "$EVIDENCE/package-net10.json"
dotnet "$metadata/bin/Release/net10.0/Metadata.dll" --compare "$EVIDENCE/canonical.json" "$EVIDENCE/package-net10.json" > "$EVIDENCE/package-net10-compare.json"
dotnet "$metadata/bin/Release/net10.0/Metadata.dll" --compare-source "$EVIDENCE/canonical.json" "$EVIDENCE/package-net10.json" > "$EVIDENCE/package-net10-compare-source.json"
```

Strict 171-row net10 metadata does not assert cross-TFM strict equality: net8/net9/net11 BCL AssemblyRef versions differ. Native/External Servo remains partial (2/12 libraries, 1/6 adapters), five previously open failures remain open; no native completeness, signing/trust, real release or Windows runtime claim follows. Root should run appropriate existing SDK regression once final inputs freeze, then arrange a separate fresh documentation result update. No acceptance result is claimed by this capsule.
