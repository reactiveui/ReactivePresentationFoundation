#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_root"
evidence_dir=${1:-$(mktemp -d "$repo_root/artifacts/service-providers-XXXXXX")}
mkdir -p "$evidence_dir"
evidence_dir=$(realpath "$evidence_dir")
product_path=$(realpath "${2:-src/RPF.WindowsBase/bin/Release/net10.0/RPF.WindowsBase.dll}")
facade_path=$(realpath "${3:-src/RPF.WindowsBase.Facade/bin/Release/net10.0/WindowsBase.dll}")
focused_dir="$repo_root/validation/ServiceProviders/FocusedTests/bin/Release/net10.0"
reference_dir=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
core_dir=/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0
metadata_library=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll
sha256sum "$product_path" "${product_path%.dll}.pdb" "$facade_path" "$(dirname "$facade_path")/RPF.WindowsBase.dll" > "$evidence_dir/actor-before.sha256"
cmp "$product_path" "$(dirname "$facade_path")/RPF.WindowsBase.dll"
for project in Metadata/MetadataReader Probe/Probe FocusedTests/FocusedTests; do
  dotnet build "validation/ServiceProviders/$project.csproj" -t:Rebuild -c Release -m:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=false -p:ProductAssemblyPath="$product_path" --nologo > "$evidence_dir/$(basename "$project")-build.log" 2>&1
done
metadata_tool=validation/ServiceProviders/Metadata/bin/Release/net10.0/MetadataReader.dll
probe_tool=validation/ServiceProviders/Probe/bin/Release/net10.0/Probe.dll
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/reference-metadata.json" "$reference_dir/WindowsBase.dll"
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/product-metadata.json" "$product_path"
for subject in reference product; do
  jq -S '.types | walk(if type=="object" then if has("methods") then .methods |= sort_by(.Name,.parameters) else . end | if has("assembly") then .assembly="OWNER" else . end else . end)' "$evidence_dir/$subject-metadata.json" > "$evidence_dir/$subject-shape.json"
done
diff -u "$evidence_dir/reference-shape.json" "$evidence_dir/product-shape.json" > "$evidence_dir/metadata-comparison.diff"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" artifacts/reference-extension-oracle/WindowsBase.dll "$evidence_dir/oracle.json"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" "$facade_path" "$evidence_dir/product-probe.json"
for subject in oracle product-probe; do
  jq -S '.rows' "$evidence_dir/$subject.json" > "$evidence_dir/$subject-observations.json"
done
diff -u "$evidence_dir/oracle-observations.json" "$evidence_dir/product-probe-observations.json" > "$evidence_dir/probe-comparison.diff"
cmp "$product_path" "$focused_dir/RPF.WindowsBase.dll"
cmp "${product_path%.dll}.pdb" "$focused_dir/RPF.WindowsBase.pdb"
RPF_SERVICE_EXPECTED_PRODUCT="$product_path" \
RPF_SERVICE_RUNTIME_PATH="$focused_dir/RPF.WindowsBase.dll" \
RPF_SERVICE_RUNTIME_EVIDENCE="$evidence_dir/runtime-identity.json" \
COMPlus_ReadyToRun=0 dotnet "$focused_dir/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$evidence_dir/coverage" > "$evidence_dir/test-run.log" 2>&1
dotnet run --no-build -c Release --project validation/ChangedCodeCoverage -- --source-root "$repo_root" --report "$evidence_dir/coverage/coverage.cobertura.xml" --receipt "$evidence_dir/coverage-receipt.json" --file src/RPF.WindowsBase/Markup/ServiceProviders.cs > "$evidence_dir/coverage-gate.txt"
sha256sum --check "$evidence_dir/actor-before.sha256" > "$evidence_dir/actor-after.txt"
sha256sum src/RPF.WindowsBase/Markup/ServiceProviders.cs > "$evidence_dir/source.sha256"
git rev-parse HEAD > "$evidence_dir/baseline.txt"
printf 'Evidence: %s\n' "$evidence_dir"
