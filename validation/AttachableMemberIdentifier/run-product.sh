#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_root"
evidence_dir=${1:-$(mktemp -d "$repo_root/artifacts/attachable-member-identifier/run-XXXXXX")}
mkdir -p "$evidence_dir"
evidence_dir=$(realpath "$evidence_dir")
product_path=${RPF_IDENTIFIER_PRODUCT_PATH:-"$repo_root/src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll"}
product_path=$(realpath "$product_path")
focused_dir="$repo_root/validation/AttachableMemberIdentifier/FocusedTests/bin/Release/net10.0"
reference_dir=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
core_dir=/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0
metadata_library=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll
sha256sum "$product_path" "${product_path%.dll}.pdb" > "$evidence_dir/actor-before.sha256"
for project in Metadata Probe Strict Prelaunch FocusedTests Caller; do
  dotnet build "validation/AttachableMemberIdentifier/$project" -t:Rebuild -c Release -m:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=false -p:IdentifierUseProduct=true -p:ProductAssemblyPath="$product_path" --nologo > "$evidence_dir/$project-build.log" 2>&1
done
metadata_tool=validation/AttachableMemberIdentifier/Metadata/bin/Release/net10.0/Metadata.dll
probe_tool=validation/AttachableMemberIdentifier/Probe/bin/Release/net10.0/Probe.dll
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/reference-metadata.json"
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/product-metadata.json" "$product_path"
for subject in reference product; do
  jq -S '.types | walk(if type=="object" then if has("methods") then .methods |= sort_by(.Name,.parameters) else . end | if has("properties") then .properties |= sort_by(.Name) else . end else . end)' "$evidence_dir/$subject-metadata.json" > "$evidence_dir/$subject-shape.json"
done
diff -u "$evidence_dir/reference-shape.json" "$evidence_dir/product-shape.json" > "$evidence_dir/metadata-comparison.diff"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" artifacts/reference-extension-oracle/System.Xaml.dll "$evidence_dir/oracle.json"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" "$product_path" "$evidence_dir/product-probe.json"
for subject in oracle product-probe; do
  # Type and string hash values vary by process. Compare the observed formula
  # result for every component pair; retain raw hashes in the original receipts.
  jq -S 'del(.sha256,.assembly) | .rows |= map(if .kind=="value" then del(.result.value.hash) else . end)' "$evidence_dir/$subject.json" > "$evidence_dir/$subject-observations.json"
  jq -e '[.rows[]|select(.kind=="value")|.result.value.hashFormula]|all' "$evidence_dir/$subject.json" > "$evidence_dir/$subject-hash-formula.txt"
done
diff -u "$evidence_dir/oracle-observations.json" "$evidence_dir/product-probe-observations.json" > "$evidence_dir/probe-comparison.diff"
caller_dir="$repo_root/validation/AttachableMemberIdentifier/Caller/bin/Release/net10.0"
sha256sum "$caller_dir/Caller.dll" > "$evidence_dir/canonical-caller-before.sha256"
cp "$product_path" "$caller_dir/System.Xaml.dll"
dotnet validation/AttachableMemberIdentifier/Prelaunch/bin/Release/net10.0/Prelaunch.dll "$product_path" "$caller_dir/System.Xaml.dll" "$evidence_dir/caller-prelaunch.json" > "$evidence_dir/caller-expected-mvid.txt"
COMPlus_ReadyToRun=0 dotnet "$caller_dir/Caller.dll" > "$evidence_dir/canonical-caller-run.txt"
test "$(tail -n 1 "$evidence_dir/canonical-caller-run.txt")" = "$(cat "$evidence_dir/caller-expected-mvid.txt")"
sha256sum --check "$evidence_dir/canonical-caller-before.sha256" > "$evidence_dir/canonical-caller-after.txt"
expected_mvid=$(dotnet validation/AttachableMemberIdentifier/Prelaunch/bin/Release/net10.0/Prelaunch.dll "$product_path" "$focused_dir/System.Xaml.dll" "$evidence_dir/prelaunch.json")
RPF_IDENTIFIER_EXPECTED_ASSEMBLY_PATH="$focused_dir/System.Xaml.dll" \
RPF_IDENTIFIER_EXPECTED_MVID="$expected_mvid" \
RPF_IDENTIFIER_RUNTIME_EVIDENCE="$evidence_dir/runtime-identity.json" \
COMPlus_ReadyToRun=0 dotnet "$focused_dir/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$evidence_dir/coverage" > "$evidence_dir/test-run.log" 2>&1
dotnet run --no-build -c Release --project validation/ChangedCodeCoverage -- --source-root "$repo_root" --report "$evidence_dir/coverage/coverage.cobertura.xml" --receipt "$evidence_dir/product-coverage-receipt.json" --file src/RPF.System.Xaml/AttachableMemberIdentifier.cs > "$evidence_dir/coverage-gate.txt"
sha256sum --check "$evidence_dir/actor-before.sha256" > "$evidence_dir/actor-after.txt"
sha256sum src/RPF.System.Xaml/AttachableMemberIdentifier.cs > "$evidence_dir/source.sha256"
git rev-parse HEAD > "$evidence_dir/baseline.txt"
gzip -n -c "$evidence_dir/coverage/coverage.cobertura.xml" > "$evidence_dir/coverage.cobertura.xml.gz"
for build_log in "$evidence_dir/"*.log; do cp "$build_log" "${build_log%.log}.txt"; done
printf 'Evidence: %s\n' "$evidence_dir"
