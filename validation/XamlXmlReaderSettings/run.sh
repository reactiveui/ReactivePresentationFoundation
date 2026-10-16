#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_root"
evidence_dir=${1:-$(mktemp -d /tmp/xaml-xml-reader-settings-XXXXXX)}
mkdir -p "$evidence_dir"
evidence_dir=$(realpath "$evidence_dir")
product_path=${2:-"$repo_root/validation/XamlXmlReaderSettings/Product/bin/Release/net10.0/System.Xaml.dll"}
if [[ $# -lt 2 ]]; then
  dotnet build validation/XamlXmlReaderSettings/Product -c Release -m:1 --nologo > "$evidence_dir/product-build.log" 2>&1
fi
product_path=$(realpath "$product_path")
for project in Metadata Probe FocusedTests; do
  dotnet build "validation/XamlXmlReaderSettings/$project" -c Release -m:1 -p:SettingsAssembly="$product_path" --nologo > "$evidence_dir/$project-build.log" 2>&1
done
dotnet build validation/ChangedCodeCoverage -c Release -m:1 --artifacts-path "$evidence_dir/gate-build" --nologo > "$evidence_dir/coverage-gate-build.log" 2>&1
reference_dir=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
core_dir=/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0
metadata_library=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll
metadata_tool=validation/XamlXmlReaderSettings/Metadata/bin/Release/net10.0/Metadata.dll
probe_tool=validation/XamlXmlReaderSettings/Probe/bin/Release/net10.0/Probe.dll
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
jq -e '[.rows[] | select(.name == "copy")] | length == 10752 and all(.equal and .uriIdentity and .assemblyIdentity and .languageIdentity and .inheritedCopy and .isolated)' "$evidence_dir/product-probe.json"
dotnet validation/XamlXmlReaderSettings/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$evidence_dir/coverage" > "$evidence_dir/test-run.log" 2>&1
dotnet "$evidence_dir/gate-build/bin/ChangedCodeCoverage/release/ChangedCodeCoverage.dll" --source-root "$repo_root" --report "$evidence_dir/coverage/coverage.cobertura.xml" --receipt "$evidence_dir/coverage/receipt.json" --file src/RPF.System.Xaml/XamlXmlReaderSettings.cs
for subject in oracle product-probe; do
  observation_hash=$(sha256sum "$evidence_dir/$subject-observations.json" | cut -d' ' -f1)
  jq --arg observationSha256 "$observation_hash" '{assembly,sha256,properties,observationSha256:$observationSha256,defaults:.rows[0:2],copyCases:([.rows[]|select(.name=="copy")]|length),allCopyChecksPass:([.rows[]|select(.name=="copy")]|all(.equal and .uriIdentity and .assemblyIdentity and .languageIdentity and .inheritedCopy and .isolated)),booleanMasks:128,uriValues:4,assemblyValues:3,languageValues:7}' "$evidence_dir/$subject.json" > "$evidence_dir/$subject-summary.json"
done
sha256sum "$product_path" "${product_path%.dll}.pdb" src/RPF.System.Xaml/XamlXmlReaderSettings.cs src/RPF.System.Xaml/XamlReaderSettings.cs "$reference_dir/System.Xaml.dll" artifacts/reference-extension-oracle/System.Xaml.dll > "$evidence_dir/inputs.sha256"
printf 'Evidence: %s\n' "$evidence_dir"
