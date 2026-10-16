#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_root"
evidence_dir=${1:-$(mktemp -d "$repo_root/artifacts/xaml-schema-context-settings/run-XXXXXX")}
mkdir -p "$evidence_dir"
evidence_dir=$(realpath "$evidence_dir")
product_path="$repo_root/src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll"
reference_dir=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
core_dir=/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0
metadata_library=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll
for project in Metadata Probe FocusedTests Strict; do
  dotnet build "validation/XamlSchemaContextSettings/$project" -t:Rebuild -c Release -m:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=false -p:SchemaUseProduct=true --nologo > "$evidence_dir/$project-build.log" 2>&1
done
metadata_tool=validation/XamlSchemaContextSettings/Metadata/bin/Release/net10.0/Metadata.dll
probe_tool=validation/XamlSchemaContextSettings/Probe/bin/Release/net10.0/Probe.dll
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/reference-metadata.json"
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/product-metadata.json" "$product_path"
for subject in reference product; do
  jq -S '.types | walk(if type=="object" then if has("methods") then .methods |= sort_by(.Name) else . end | if has("properties") then .properties |= sort_by(.Name) else . end else . end)' "$evidence_dir/$subject-metadata.json" > "$evidence_dir/$subject-shape.json"
done
diff -u "$evidence_dir/reference-shape.json" "$evidence_dir/product-shape.json" > "$evidence_dir/metadata-comparison.diff"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" artifacts/reference-extension-oracle/System.Xaml.dll "$evidence_dir/oracle.json"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" "$product_path" "$evidence_dir/product-probe.json"
for subject in oracle product-probe; do
  jq -S 'del(.sha256)' "$evidence_dir/$subject.json" > "$evidence_dir/$subject-observations.json"
done
diff -u "$evidence_dir/oracle-observations.json" "$evidence_dir/product-probe-observations.json" > "$evidence_dir/probe-comparison.diff"
dotnet validation/XamlSchemaContextSettings/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$evidence_dir/coverage" > "$evidence_dir/test-run.log" 2>&1
dotnet run --no-build -c Release --project validation/ChangedCodeCoverage -- --source-root "$repo_root" --report "$evidence_dir/coverage/coverage.cobertura.xml" --receipt "$evidence_dir/coverage/receipt.json" --file src/RPF.System.Xaml/XamlSchemaContextSettings.cs
sha256sum "$product_path" "${product_path%.dll}.pdb" src/RPF.System.Xaml/XamlSchemaContextSettings.cs > "$evidence_dir/product-sha256.txt"
git rev-parse HEAD > "$evidence_dir/baseline.txt"
git diff --no-index /dev/null src/RPF.System.Xaml/XamlSchemaContextSettings.cs > "$evidence_dir/product.diff" || test "$?" -eq 1
printf 'Evidence: %s\n' "$evidence_dir"
