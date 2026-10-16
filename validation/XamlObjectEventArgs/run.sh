#!/usr/bin/env bash
set -euo pipefail
export DOTNET_PROCESSOR_COUNT=2
repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_root"
dotnet=/workspace/toolchains/dotnet/dotnet
mkdir -p artifacts/xaml-object-event-args
evidence_dir=${1:-$(mktemp -d "$repo_root/artifacts/xaml-object-event-args/run-XXXXXX")}
mkdir -p "$evidence_dir"
evidence_dir=$(realpath "$evidence_dir")
product_path=${XAML_EVENT_ARGS_ASSEMBLY:-"$repo_root/src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll"}
product_path=$(realpath "$product_path")
reference_dir=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
core_dir=/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0
metadata_library=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll
# No product builds: the coordinator supplies the frozen, centrally built DLL.
sha256sum "$product_path" "${product_path%.dll}.pdb" src/RPF.System.Xaml/XamlObjectEventArgs.cs > "$evidence_dir/product-inputs.sha256"
for project in Metadata Probe FocusedTests; do
  "$dotnet" build "validation/XamlObjectEventArgs/$project" -c Release -m:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=false -p:EventArgsAssemblyPath="$product_path" --nologo > "$evidence_dir/$project-build.log" 2>&1
done
metadata_tool=validation/XamlObjectEventArgs/Metadata/bin/Release/net10.0/Metadata.dll
probe_tool=validation/XamlObjectEventArgs/Probe/bin/Release/net10.0/Probe.dll
"$dotnet" "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/reference-metadata.json"
"$dotnet" "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/product-metadata.json" "$product_path"
for subject in reference product; do
  jq -S '.types' "$evidence_dir/$subject-metadata.json" > "$evidence_dir/$subject-shape.json"
done
diff -u "$evidence_dir/reference-shape.json" "$evidence_dir/product-shape.json" > "$evidence_dir/metadata-comparison.diff"
# Probe.dll is compiled against the genuine reference above and unchanged for both runs.
sha256sum "$probe_tool" > "$evidence_dir/caller-input.sha256"
COMPlus_ReadyToRun=0 "$dotnet" "$probe_tool" artifacts/reference-extension-oracle/System.Xaml.dll "$evidence_dir/oracle.json"
COMPlus_ReadyToRun=0 "$dotnet" "$probe_tool" "$product_path" "$evidence_dir/product-probe.json"
sha256sum -c "$evidence_dir/caller-input.sha256"
for subject in oracle product-probe; do
  jq -S 'del(.sha256)' "$evidence_dir/$subject.json" > "$evidence_dir/$subject-observations.json"
done
diff -u "$evidence_dir/oracle-observations.json" "$evidence_dir/product-probe-observations.json" > "$evidence_dir/probe-comparison.diff"
jq -e '.rows | length == 18 and (.[0] | .success == false and .exception == "System.ArgumentNullException" and .paramName == "instance") and (.[1:] | all(.success and .retained and .repeated and .line == 0 and .position == 0 and .sourceUri == null and .mutationVisible and .baseEventArgs and .lineInfoUntouched))' "$evidence_dir/product-probe.json"
runtime_dir=validation/XamlObjectEventArgs/FocusedTests/bin/Release/net10.0
mkdir -p "$evidence_dir/runtime-before"
cp "$runtime_dir/System.Xaml.dll" "$runtime_dir/System.Xaml.pdb" "$evidence_dir/runtime-before/"
cmp "$product_path" "$runtime_dir/System.Xaml.dll"
cmp "${product_path%.dll}.pdb" "$runtime_dir/System.Xaml.pdb"
XAML_OBJECT_EVENT_ARGS_ACTOR="$product_path" XAML_OBJECT_EVENT_ARGS_RUNTIME_RECORD="$evidence_dir/runtime-guard.json" "$dotnet" "$runtime_dir/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$evidence_dir/coverage" > "$evidence_dir/test-run.log" 2>&1
cmp "$evidence_dir/runtime-before/System.Xaml.dll" "$runtime_dir/System.Xaml.dll"
cmp "$evidence_dir/runtime-before/System.Xaml.pdb" "$runtime_dir/System.Xaml.pdb"
sha256sum "$runtime_dir/System.Xaml.dll" "$runtime_dir/System.Xaml.pdb" > "$evidence_dir/runtime-restored.sha256"
"$dotnet" run --no-build -c Release --project validation/ChangedCodeCoverage -- --source-root "$repo_root" --report "$evidence_dir/coverage/coverage.cobertura.xml" --receipt "$evidence_dir/coverage/receipt.json" --file src/RPF.System.Xaml/XamlObjectEventArgs.cs
sha256sum -c "$evidence_dir/product-inputs.sha256"
printf 'Evidence: %s\n' "$evidence_dir"
