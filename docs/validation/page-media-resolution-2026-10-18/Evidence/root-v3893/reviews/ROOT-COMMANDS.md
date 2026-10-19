# Root command sequence

These commands are a deterministic execution skeleton for `ROOT-GATES.md`. They do not
replace receipt review. Run from the repository root in the existing root-owned
composition; do not reset or clean unrelated work.

```bash
set -euo pipefail
rpf_packet=/workspace/scratch/page-media-rebase-v3893
rpf_repo=/workspace/ReactivePresentationFoundation
rpf_evidence=$rpf_repo/docs/validation/page-media-resolution-2026-10-18/Evidence/root-v3893
rpf_work=$(mktemp -d /tmp/page-media-v3893.XXXXXX)

cd "$rpf_packet"
sha256sum -c SHA256SUMS | tee "$rpf_work/packet-seal.txt"
rpf_authority_log=$rpf_work/authority-rehash.txt
: > "$rpf_authority_log"
while read -r rpf_expected rpf_path; do
  case "$rpf_path" in
    /*)
      rpf_actual=$(sha256sum "$rpf_path" | cut -d' ' -f1)
      test "$rpf_actual" = "$rpf_expected"
      printf '%s  %s\n' "$rpf_actual" "$rpf_path" >> "$rpf_authority_log"
      ;;
  esac
done < authority/INPUTS.sha256
rpf_source_archive=/workspace/scratch/genuine-source-recovery-v3035/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d.tar.gz
while read -r rpf_expected rpf_path; do
  case "$rpf_path" in
    wpf-*)
      rpf_actual=$(tar -xOf "$rpf_source_archive" "$rpf_path" | sha256sum | cut -d' ' -f1)
      test "$rpf_actual" = "$rpf_expected"
      printf '%s  %s\n' "$rpf_actual" "$rpf_path" >> "$rpf_authority_log"
      ;;
  esac
done < authority/INPUTS.sha256
cd "$rpf_repo"
git status --porcelain=v1 -z --untracked-files=all > "$rpf_work/status-before.bin"
rpf_status=$(sha256sum "$rpf_work/status-before.bin" | cut -d' ' -f1)

dotnet run --project "$rpf_packet/tools/PacketIntegrator/PacketIntegrator.csproj" \
  -c Release -p:BaseIntermediateOutputPath="$rpf_work/integrator-obj/" \
  -p:OutputPath="$rpf_work/integrator-out/" -- \
  check-a "$rpf_packet" "$rpf_repo" "$rpf_work/check-a.json" - "$rpf_status"
dotnet run --project "$rpf_packet/tools/PacketIntegrator/PacketIntegrator.csproj" \
  -c Release --no-restore -p:BaseIntermediateOutputPath="$rpf_work/integrator-obj/" \
  -p:OutputPath="$rpf_work/integrator-out/" -- \
  apply-a "$rpf_packet" "$rpf_repo" "$rpf_work/apply-a.json" - "$rpf_status"

mkdir -p "$rpf_evidence"/{authority,configuration,integration,build,tests,callers,coverage,metadata/standalone,metadata/package,package,documentation,reviews,final}
cp "$rpf_work/status-before.bin" "$rpf_work/check-a.json" "$rpf_work/apply-a.json" "$rpf_evidence/integration/"
cp "$rpf_work/packet-seal.txt" "$rpf_work/authority-rehash.txt" "$rpf_evidence/authority/"
cp "$rpf_packet"/authority/* "$rpf_evidence/authority/"
cp "$rpf_packet"/SHA256SUMS "$rpf_packet"/ACCEPTED-SHA256SUMS \
  "$rpf_packet"/BASE-SHA256SUMS \
  "$rpf_packet"/LINEAGE.tsv "$rpf_packet"/INTEGRATION-MAP.tsv \
  "$rpf_packet"/STATE-PINS.tsv "$rpf_packet"/CONTRACT.md "$rpf_packet"/ROOT-GATES.md \
  "$rpf_packet"/ROOT-COMMANDS.md "$rpf_packet"/REVIEW.md \
  "$rpf_packet"/INDEPENDENT-REVIEW.md "$rpf_packet"/REBASE-REVIEW.md \
  "$rpf_evidence/reviews/"
mkdir -p "$rpf_evidence/configuration/selectors" "$rpf_evidence/configuration/packet-tools"
cp "$rpf_packet"/templates/metadata-actors.tsv "$rpf_packet"/templates/package-paths.txt \
  "$rpf_evidence/configuration/"
cp "$rpf_packet"/payload/phase-a/validation/ReachPrintValueCarriersParityV3726/changed-lines-*.json \
  "$rpf_evidence/configuration/selectors/"
cp -a "$rpf_packet"/tools/. "$rpf_evidence/configuration/packet-tools/"
cp "$rpf_packet/templates/package-paths.txt" "$rpf_evidence/package/expected-paths.txt"
```

Restore once under the reviewed repository policy. Then build the owner, focused project,
and candidate caller separately for every target, retaining binlogs and output. Do not use
coverage-instrumented outputs as admitted actors.

```sh
dotnet restore src/RPF.ReachFramework/RPF.ReachFramework.csproj \
  2>&1 | tee "$rpf_evidence/build/owner-restore.log"
dotnet restore validation/ReachPrintValueCarriersParityV3726/ReachPrintValueCarriersParityV3726.csproj \
  2>&1 | tee "$rpf_evidence/tests/focused-restore.log"
dotnet restore validation/ReachPrintValueCarriersParityV3726/CandidateCaller.csproj \
  2>&1 | tee "$rpf_evidence/callers/candidate-restore.log"

for rpf_tfm in net8.0 net9.0 net10.0 net11.0; do
  for rpf_project in \
    src/RPF.ReachFramework/RPF.ReachFramework.csproj \
    validation/ReachPrintValueCarriersParityV3726/ReachPrintValueCarriersParityV3726.csproj \
    validation/ReachPrintValueCarriersParityV3726/CandidateCaller.csproj; do
    rpf_project_name=$(basename "$rpf_project" .csproj)
    dotnet msbuild "$rpf_project" -p:Configuration=Release -p:TargetFramework="$rpf_tfm" \
      -getProperty:Configuration,TargetFramework,TargetFrameworks,AssemblyName,PackageId,DefineConstants,Nullable,TreatWarningsAsErrors,WarningsAsErrors,WarningsNotAsErrors,NoWarn,RunAnalyzers,RunAnalyzersDuringBuild,AnalysisLevel,AnalysisMode,EnableNETAnalyzers,GenerateDocumentationFile,PublicSign,SignAssembly,AssemblyOriginatorKeyFile,OutputPath,IntermediateOutputPath \
      -getItem:Compile,Analyzer,EditorConfigFiles,ProjectReference,PackageReference,Reference,None,Content \
      > "$rpf_evidence/configuration/$rpf_project_name-$rpf_tfm.json" \
      2> "$rpf_evidence/configuration/$rpf_project_name-$rpf_tfm.stderr"
  done
  dotnet build src/RPF.ReachFramework/RPF.ReachFramework.csproj -c Release -f "$rpf_tfm" \
    --no-restore --disable-build-servers -p:UseSharedCompilation=false -warnaserror \
    -bl:"$rpf_evidence/build/owner-$rpf_tfm.binlog" \
    2>&1 | tee "$rpf_evidence/build/owner-$rpf_tfm.log"
  dotnet build validation/ReachPrintValueCarriersParityV3726/ReachPrintValueCarriersParityV3726.csproj \
    -c Release -f "$rpf_tfm" --no-restore --disable-build-servers \
    -p:UseSharedCompilation=false -warnaserror \
    -bl:"$rpf_evidence/tests/focused-$rpf_tfm.binlog" \
    2>&1 | tee "$rpf_evidence/tests/focused-$rpf_tfm-build.log"
  dotnet run --project validation/ReachPrintValueCarriersParityV3726/ReachPrintValueCarriersParityV3726.csproj \
    -c Release -f "$rpf_tfm" --no-build --no-restore -- \
    --progress off --report-trx --report-trx-filename "focused-$rpf_tfm.trx" \
    --results-directory "$rpf_evidence/tests" \
    2>&1 | tee "$rpf_evidence/tests/focused-$rpf_tfm-run.log"
  dotnet build validation/ReachPrintValueCarriersParityV3726/CandidateCaller.csproj \
    -c Release -f "$rpf_tfm" --no-restore --disable-build-servers \
    -p:UseSharedCompilation=false -warnaserror \
    -bl:"$rpf_evidence/callers/candidate-$rpf_tfm.binlog" \
    2>&1 | tee "$rpf_evidence/callers/candidate-$rpf_tfm-build.log"
  dotnet run --project validation/ReachPrintValueCarriersParityV3726/CandidateCaller.csproj \
    -c Release -f "$rpf_tfm" --no-build --no-restore \
    2>&1 | tee "$rpf_evidence/callers/candidate-$rpf_tfm-run.json"
done

dotnet build validation/ReachPrintValueCarriersParityV3726/GenuineCaller.csproj \
  -c Release -p:OfficialReferenceDirectory=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0 \
  --disable-build-servers -p:UseSharedCompilation=false -warnaserror \
  -bl:"$rpf_evidence/callers/genuine-reference.binlog" \
  2>&1 | tee "$rpf_evidence/callers/genuine-reference-build.log"

dotnet build "$rpf_packet/tools/CallerMetadata/CallerMetadata.csproj" -c Release \
  -p:BaseIntermediateOutputPath="$rpf_work/caller-metadata-obj/" \
  -p:OutputPath="$rpf_work/caller-metadata-out/" \
  --disable-build-servers -p:UseSharedCompilation=false -warnaserror \
  2>&1 | tee "$rpf_evidence/callers/caller-metadata-tool-build.log"
rpf_genuine_caller=validation/ReachPrintValueCarriersParityV3726/bin/Release/net10.0/PageMediaGenuineReferenceCaller.dll
test -f "$rpf_genuine_caller"
dotnet run --project "$rpf_packet/tools/CallerMetadata/CallerMetadata.csproj" \
  -c Release --no-build --no-restore \
  -p:BaseIntermediateOutputPath="$rpf_work/caller-metadata-obj/" \
  -p:OutputPath="$rpf_work/caller-metadata-out/" -- \
  extract "$rpf_genuine_caller" > "$rpf_evidence/callers/genuine-reference-metadata.json"
for rpf_tfm in net8.0 net9.0 net10.0 net11.0; do
  rpf_candidate_caller=validation/ReachPrintValueCarriersParityV3726/bin/Release/$rpf_tfm/PageMediaCandidateCaller.dll
  test -f "$rpf_candidate_caller"
  dotnet run --project "$rpf_packet/tools/CallerMetadata/CallerMetadata.csproj" \
    -c Release --no-build --no-restore \
    -p:BaseIntermediateOutputPath="$rpf_work/caller-metadata-obj/" \
    -p:OutputPath="$rpf_work/caller-metadata-out/" -- \
    extract "$rpf_candidate_caller" > "$rpf_evidence/callers/candidate-$rpf_tfm-metadata.json"
  dotnet run --project "$rpf_packet/tools/CallerMetadata/CallerMetadata.csproj" \
    -c Release --no-build --no-restore \
    -p:BaseIntermediateOutputPath="$rpf_work/caller-metadata-obj/" \
    -p:OutputPath="$rpf_work/caller-metadata-out/" -- \
    compare "$rpf_evidence/callers/genuine-reference-metadata.json" \
    "$rpf_evidence/callers/candidate-$rpf_tfm-metadata.json" \
    > "$rpf_evidence/callers/candidate-$rpf_tfm-memberref-compare.json"
done

for rpf_rule in RCS1169:6 SST1424:6 SST2241:6 SST1420:6 PSH1223:2 SST1486:2 SST2249:2; do
  rpf_rule_id=${rpf_rule%:*}
  rpf_rule_count=${rpf_rule#*:}
  test "$(rg -o "\"$rpf_rule_id\"" src/RPF.ReachFramework/PageMediaSize.cs src/RPF.ReachFramework/PageResolution.cs | wc -l)" -eq "$rpf_rule_count"
done
sha256sum validation/ReachPrintValueCarriersParityV3726/Caller.cs \
  > "$rpf_evidence/callers/shared-caller.sha256"
```

Review the twelve evaluated JSON files before continuing. On each owner target require an
active analyzer set, warnings-as-errors, no weakening for the seven named diagnostics, and
no complete `CODE_ANALYSIS` token in `DefineConstants`. The admitted strict builds must
have zero warnings and errors. The source-count loop fixes the complete narrow suppression
set; the metadata comparisons below prove that none of those conditional attributes were
emitted.

Collect the one positive net10 report, run both positive gates, create the controlled
negative, require size failure, and prove resolution isolation. Capture the expected exit 1
without disabling fail-fast for any other command.

```sh
dotnet run --project validation/ReachPrintValueCarriersParityV3726/ReachPrintValueCarriersParityV3726.csproj \
  -c Release -f net10.0 --no-build --no-restore -- \
  --progress off --coverage --coverage-output-format cobertura \
  --coverage-output "$rpf_evidence/coverage/coverage.cobertura.xml" \
  --results-directory "$rpf_evidence/coverage" \
  2>&1 | tee "$rpf_evidence/coverage/coverage-run.log"

for rpf_name in page-media-size page-resolution; do
  dotnet run --project validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj -c Release -- \
    --source-root "$rpf_repo" \
    --report "$rpf_evidence/coverage/coverage.cobertura.xml" \
    --receipt "$rpf_evidence/coverage/$rpf_name-positive.json" \
    --manifest "validation/ReachPrintValueCarriersParityV3726/changed-lines-$rpf_name.json"
done

dotnet run --project "$rpf_packet/tools/CoverageNegative/CoverageNegative.csproj" -c Release \
  -p:BaseIntermediateOutputPath="$rpf_work/coverage-negative-obj/" \
  -p:OutputPath="$rpf_work/coverage-negative-out/" -- \
  "$rpf_evidence/coverage/coverage.cobertura.xml" \
  "$rpf_evidence/coverage/page-media-size-negative.cobertura.xml" \
  "$rpf_evidence/coverage/page-media-size-negative-mutation.json" \
  src/RPF.ReachFramework/PageMediaSize.cs

set +e
dotnet run --project validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj -c Release -- \
  --source-root "$rpf_repo" \
  --report "$rpf_evidence/coverage/page-media-size-negative.cobertura.xml" \
  --receipt "$rpf_evidence/coverage/page-media-size-negative.json" \
  --manifest validation/ReachPrintValueCarriersParityV3726/changed-lines-page-media-size.json
rpf_negative_exit=$?
set -e
test "$rpf_negative_exit" -eq 1
dotnet run --project validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj -c Release -- \
  --source-root "$rpf_repo" \
  --report "$rpf_evidence/coverage/page-media-size-negative.cobertura.xml" \
  --receipt "$rpf_evidence/coverage/page-resolution-negative-control.json" \
  --manifest validation/ReachPrintValueCarriersParityV3726/changed-lines-page-resolution.json
```

For carrier and enum metadata, build the sealed packet tool and the state-pinned repository
enum gate. Before packing, extract both carriers and both dependent enums from REF, runtime,
and all four standalone actors. Run public comparisons against both REF and runtime,
private-field comparisons against runtime, and enum comparisons against both authorities.
The packet enum view preserves declaration order, numeric flags, layout, emitted attributes,
and raw constant blobs while excluding image-specific tokens, RVAs, and signature encodings.
The retained enum gate also compares every candidate with the four pinned authority JSON
contracts. Set the two official reference directories required by MetadataLoadContext and
resolve assembly actors only through the sealed TSV.

```sh
dotnet build "$rpf_packet/tools/CarrierMetadata/CarrierMetadata.csproj" -c Release \
  -p:BaseIntermediateOutputPath="$rpf_work/carrier-metadata-obj/" \
  -p:OutputPath="$rpf_work/carrier-metadata-out/" \
  --disable-build-servers -p:UseSharedCompilation=false -warnaserror \
  2>&1 | tee "$rpf_evidence/metadata/carrier-tool-build.log"
dotnet build docs/validation/reach-enums-2026-10-18/metadata-gate/EnumMetadataGate.csproj -c Release \
  -p:BaseIntermediateOutputPath="$rpf_work/enum-metadata-obj/" \
  -p:OutputPath="$rpf_work/enum-metadata-out/" \
  --disable-build-servers -p:UseSharedCompilation=false -warnaserror \
  2>&1 | tee "$rpf_evidence/metadata/enum-tool-build.log"
export OFFICIAL_DESKTOP_REF=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
export OFFICIAL_CORE_REF=/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0

rpf_extract_actor() {
  rpf_role=$1
  rpf_actor=$2
  rpf_metadata_dir=$3
  for rpf_type in PageMediaSize PageResolution PageMediaSizeName PageQualitativeResolution; do
    dotnet run --project "$rpf_packet/tools/CarrierMetadata/CarrierMetadata.csproj" \
      -c Release --no-build --no-restore \
      -p:BaseIntermediateOutputPath="$rpf_work/carrier-metadata-obj/" \
      -p:OutputPath="$rpf_work/carrier-metadata-out/" -- \
      extract "$rpf_actor" "System.Printing.$rpf_type" \
      > "$rpf_metadata_dir/$rpf_role-$rpf_type.json"
  done
}

rpf_compare_actor() {
  rpf_role=$1
  rpf_metadata_dir=$2
  for rpf_type in PageMediaSize PageResolution; do
    rpf_candidate=$rpf_metadata_dir/$rpf_role-$rpf_type.json
    dotnet run --project "$rpf_packet/tools/CarrierMetadata/CarrierMetadata.csproj" \
      -c Release --no-build --no-restore \
      -p:BaseIntermediateOutputPath="$rpf_work/carrier-metadata-obj/" \
      -p:OutputPath="$rpf_work/carrier-metadata-out/" -- \
      compare-public "$rpf_evidence/metadata/standalone/reference-$rpf_type.json" "$rpf_candidate" \
      > "$rpf_metadata_dir/$rpf_role-$rpf_type-compare-public-ref.json"
    dotnet run --project "$rpf_packet/tools/CarrierMetadata/CarrierMetadata.csproj" \
      -c Release --no-build --no-restore \
      -p:BaseIntermediateOutputPath="$rpf_work/carrier-metadata-obj/" \
      -p:OutputPath="$rpf_work/carrier-metadata-out/" -- \
      compare-public "$rpf_evidence/metadata/standalone/runtime-$rpf_type.json" "$rpf_candidate" \
      > "$rpf_metadata_dir/$rpf_role-$rpf_type-compare-public-runtime.json"
    dotnet run --project "$rpf_packet/tools/CarrierMetadata/CarrierMetadata.csproj" \
      -c Release --no-build --no-restore \
      -p:BaseIntermediateOutputPath="$rpf_work/carrier-metadata-obj/" \
      -p:OutputPath="$rpf_work/carrier-metadata-out/" -- \
      compare-runtime "$rpf_evidence/metadata/standalone/runtime-$rpf_type.json" "$rpf_candidate" \
      > "$rpf_metadata_dir/$rpf_role-$rpf_type-compare-runtime.json"
  done
  for rpf_type in PageMediaSizeName PageQualitativeResolution; do
    rpf_candidate=$rpf_metadata_dir/$rpf_role-$rpf_type.json
    for rpf_authority_role in reference runtime; do
      dotnet run --project "$rpf_packet/tools/CarrierMetadata/CarrierMetadata.csproj" \
        -c Release --no-build --no-restore \
        -p:BaseIntermediateOutputPath="$rpf_work/carrier-metadata-obj/" \
        -p:OutputPath="$rpf_work/carrier-metadata-out/" -- \
        compare-enum "$rpf_evidence/metadata/standalone/$rpf_authority_role-$rpf_type.json" "$rpf_candidate" \
        > "$rpf_metadata_dir/$rpf_role-$rpf_type-compare-$rpf_authority_role.json"
    done
  done
}

rpf_compare_enum_actor() {
  rpf_role=$1
  rpf_actor=$2
  rpf_metadata_dir=$3
  rpf_actor_hash=$(sha256sum "$rpf_actor" | cut -d' ' -f1)
  for rpf_type in PageMediaSizeName PageQualitativeResolution; do
    rpf_candidate=$rpf_metadata_dir/$rpf_role-$rpf_type-retained-enum.json
    dotnet run --project docs/validation/reach-enums-2026-10-18/metadata-gate/EnumMetadataGate.csproj \
      -c Release --no-build --no-restore \
      -p:BaseIntermediateOutputPath="$rpf_work/enum-metadata-obj/" \
      -p:OutputPath="$rpf_work/enum-metadata-out/" -- \
      extract "$rpf_actor" "$rpf_actor_hash" "System.Printing.$rpf_type" "$OFFICIAL_CORE_REF" \
      > "$rpf_candidate"
    for rpf_authority_role in reference runtime; do
      dotnet run --project docs/validation/reach-enums-2026-10-18/metadata-gate/EnumMetadataGate.csproj \
        -c Release --no-build --no-restore \
        -p:BaseIntermediateOutputPath="$rpf_work/enum-metadata-obj/" \
        -p:OutputPath="$rpf_work/enum-metadata-out/" -- \
        compare \
        "docs/validation/reach-enums-2026-10-18/raw-metadata/System.Printing.$rpf_type/$rpf_authority_role.json" \
        "$rpf_candidate" \
        > "$rpf_metadata_dir/$rpf_role-$rpf_type-retained-compare-$rpf_authority_role.json"
    done
  done
}

while IFS=$'\t' read -r rpf_role rpf_location; do
  test "$rpf_role" = role && continue
  case "$rpf_role" in package-*) continue ;; esac
  case "$rpf_location" in
    absolute:*) rpf_actor=${rpf_location#absolute:} ;;
    repository:*) rpf_actor=$rpf_repo/${rpf_location#repository:} ;;
    *) exit 1 ;;
  esac
  rpf_extract_actor "$rpf_role" "$rpf_actor" "$rpf_evidence/metadata/standalone"
done < "$rpf_packet/templates/metadata-actors.tsv"

for rpf_role in standalone-net8.0 standalone-net9.0 standalone-net10.0 standalone-net11.0; do
  rpf_compare_actor "$rpf_role" "$rpf_evidence/metadata/standalone"
  rpf_tfm=${rpf_role#standalone-}
  rpf_compare_enum_actor "$rpf_role" \
    "$rpf_repo/src/RPF.ReachFramework/bin/Release/$rpf_tfm/ReachFramework.dll" \
    "$rpf_evidence/metadata/standalone"
done
```

Only after those standalone comparisons pass, pack without rebuilding and compare the exact
sorted archive path set. Require each packaged DLL and XML file to be byte-identical to its
matching standalone output, then extract and compare the four package actors.

```sh
dotnet pack src/RPF.ReachFramework/RPF.ReachFramework.csproj -c Release \
  --no-build --no-restore --disable-build-servers \
  -bl:"$rpf_evidence/package/pack.binlog" \
  2>&1 | tee "$rpf_evidence/package/pack.log"
rpf_package_list=$rpf_work/package-files.txt
find src/RPF.ReachFramework/bin/Release -maxdepth 1 -type f -name 'RPF.ReachFramework.*.nupkg' -print > "$rpf_package_list"
test "$(wc -l < "$rpf_package_list")" -eq 1
rpf_package=$(sed -n '1p' "$rpf_package_list")
cp "$rpf_package" "$rpf_evidence/package/RPF.ReachFramework.nupkg"
LC_ALL=C unzip -Z1 "$rpf_evidence/package/RPF.ReachFramework.nupkg" | LC_ALL=C sort \
  > "$rpf_evidence/package/actual-paths.txt"
cmp "$rpf_evidence/package/expected-paths.txt" "$rpf_evidence/package/actual-paths.txt"
mkdir -p "$rpf_evidence/package/extracted"
unzip -q "$rpf_evidence/package/RPF.ReachFramework.nupkg" -d "$rpf_evidence/package/extracted"

for rpf_tfm in net8.0 net9.0 net10.0 net11.0; do
  cmp "src/RPF.ReachFramework/bin/Release/$rpf_tfm/ReachFramework.dll" \
    "$rpf_evidence/package/extracted/lib/$rpf_tfm/ReachFramework.dll"
  cmp "src/RPF.ReachFramework/bin/Release/$rpf_tfm/ReachFramework.xml" \
    "$rpf_evidence/package/extracted/lib/$rpf_tfm/ReachFramework.xml"
done

while IFS=$'\t' read -r rpf_role rpf_location; do
  test "$rpf_role" = role && continue
  case "$rpf_role" in package-*) ;; *) continue ;; esac
  case "$rpf_location" in
    evidence:*) rpf_actor=$rpf_evidence/${rpf_location#evidence:} ;;
    *) exit 1 ;;
  esac
  rpf_extract_actor "$rpf_role" "$rpf_actor" "$rpf_evidence/metadata/package"
done < "$rpf_packet/templates/metadata-actors.tsv"

for rpf_role in package-net8.0 package-net9.0 package-net10.0 package-net11.0; do
  rpf_compare_actor "$rpf_role" "$rpf_evidence/metadata/package"
  rpf_tfm=${rpf_role#package-}
  rpf_compare_enum_actor "$rpf_role" \
    "$rpf_evidence/package/extracted/lib/$rpf_tfm/ReachFramework.dll" \
    "$rpf_evidence/metadata/package"
done
```

Seed a fresh phase-B staging directory, rename the result template, copy the four exact
post-bounded-acceptance navigation postimages to their repository-relative names, and edit
only that staging tree from retained results. Then guard and apply it exactly.

```sh
rpf_stage=$rpf_work/phase-b
mkdir -p "$rpf_stage/docs/validation/page-media-resolution-2026-10-18" "$rpf_stage/docs/consumer"
cp "$rpf_packet/payload/phase-b/docs/page-media-size-and-resolution.md" "$rpf_stage/docs/"
cp "$rpf_packet/payload/phase-b/docs/validation/page-media-resolution-2026-10-18/README.md" "$rpf_stage/docs/validation/page-media-resolution-2026-10-18/"
cp "$rpf_packet/payload/phase-b/docs/validation/page-media-resolution-2026-10-18/PINS.md" "$rpf_stage/docs/validation/page-media-resolution-2026-10-18/"
cp "$rpf_packet/payload/phase-b/docs/validation/page-media-resolution-2026-10-18/ROOT-RESULTS-PENDING.md" "$rpf_stage/docs/validation/page-media-resolution-2026-10-18/ROOT-RESULTS.md"
cp "$rpf_packet/navigation/postimages/README.md" "$rpf_stage/README.md"
cp "$rpf_packet/navigation/postimages/docs-consumer-README.md" "$rpf_stage/docs/consumer/README.md"
cp "$rpf_packet/navigation/postimages/docs-consumer-compatibility-evidence.md" "$rpf_stage/docs/consumer/compatibility-evidence.md"
cp "$rpf_packet/navigation/postimages/docs-api-parity-worklist.md" "$rpf_stage/docs/api-parity-worklist.md"

# Populate every page-media result and navigation disposition in $rpf_stage from receipts.
git status --porcelain=v1 -z --untracked-files=all > "$rpf_work/status-before-b.bin"
rpf_status_b=$(sha256sum "$rpf_work/status-before-b.bin" | cut -d' ' -f1)
dotnet run --project "$rpf_packet/tools/PacketIntegrator/PacketIntegrator.csproj" \
  -c Release --no-restore -p:BaseIntermediateOutputPath="$rpf_work/integrator-obj/" \
  -p:OutputPath="$rpf_work/integrator-out/" -- \
  check-b "$rpf_packet" "$rpf_repo" "$rpf_work/check-b.json" "$rpf_stage" "$rpf_status_b"
dotnet run --project "$rpf_packet/tools/PacketIntegrator/PacketIntegrator.csproj" \
  -c Release --no-restore -p:BaseIntermediateOutputPath="$rpf_work/integrator-obj/" \
  -p:OutputPath="$rpf_work/integrator-out/" -- \
  apply-b "$rpf_packet" "$rpf_repo" "$rpf_work/apply-b.json" "$rpf_stage" "$rpf_status_b"
cp "$rpf_work/check-b.json" "$rpf_work/apply-b.json" "$rpf_evidence/integration/"
```

Finally generate and verify the evidence manifest, create one exact path ledger, force-add
every ignored receipt, add normal files, and prove every ledger row is tracked. Record the
index-blob/working-byte equality and obtain independent PASS before admission.

```sh
(
  cd "$rpf_evidence"
  find . -type f ! -name MANIFEST.sha256 -print | LC_ALL=C sort > final/evidence-paths.txt
  printf './MANIFEST.sha256\n' >> final/evidence-paths.txt
  LC_ALL=C sort -u -o final/evidence-paths.txt final/evidence-paths.txt
  find . -type f ! -name MANIFEST.sha256 -print0 | LC_ALL=C sort -z \
    | xargs -0 sha256sum > MANIFEST.sha256
  sha256sum -c MANIFEST.sha256
)

while IFS= read -r rpf_path; do
  rpf_relative=${rpf_evidence#"$rpf_repo/"}/${rpf_path#./}
  if git check-ignore --no-index -q -- "$rpf_relative"; then
    git add -f -- "$rpf_relative"
  else
    git add -- "$rpf_relative"
  fi
done < "$rpf_evidence/final/evidence-paths.txt"

rpf_integrated_paths=$rpf_work/integrated-paths.txt
cat > "$rpf_integrated_paths" <<'EOF'
README.md
docs/api-parity-worklist.md
docs/consumer/README.md
docs/consumer/compatibility-evidence.md
docs/page-media-size-and-resolution.md
docs/validation/page-media-resolution-2026-10-18/PINS.md
docs/validation/page-media-resolution-2026-10-18/README.md
docs/validation/page-media-resolution-2026-10-18/ROOT-RESULTS.md
src/RPF.ReachFramework/NOTICE.txt
src/RPF.ReachFramework/PageMediaSize.cs
src/RPF.ReachFramework/PageResolution.cs
src/RPF.ReachFramework/README.md
src/RPF.ReachFramework/RPF.ReachFramework.csproj
validation/ReachPrintValueCarriersParityV3726/Caller.cs
validation/ReachPrintValueCarriersParityV3726/CandidateCaller.csproj
validation/ReachPrintValueCarriersParityV3726/Contracts.cs
validation/ReachPrintValueCarriersParityV3726/GenuineCaller.csproj
validation/ReachPrintValueCarriersParityV3726/ReachPrintValueCarriersParityV3726.csproj
validation/ReachPrintValueCarriersParityV3726/changed-lines-page-media-size.json
validation/ReachPrintValueCarriersParityV3726/changed-lines-page-resolution.json
EOF

while IFS= read -r rpf_relative; do
  if git check-ignore --no-index -q -- "$rpf_relative"; then
    git add -f -- "$rpf_relative"
  else
    git add -- "$rpf_relative"
  fi
done < "$rpf_integrated_paths"

while IFS= read -r rpf_path; do
  rpf_relative=${rpf_evidence#"$rpf_repo/"}/${rpf_path#./}
  git ls-files --error-unmatch -- "$rpf_relative" >/dev/null
  test "$(git hash-object -- "$rpf_relative")" = "$(git rev-parse ":$rpf_relative")"
done < "$rpf_evidence/final/evidence-paths.txt"

while IFS= read -r rpf_relative; do
  git ls-files --error-unmatch -- "$rpf_relative" >/dev/null
  test "$(git hash-object -- "$rpf_relative")" = "$(git rev-parse ":$rpf_relative")"
done < "$rpf_integrated_paths"
```
