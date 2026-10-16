#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_root"
evidence_dir=${1:-"$repo_root/validation/XamlDeferLoadAttribute/records/product"}
mkdir -p "$evidence_dir"
evidence_dir=$(realpath "$evidence_dir")
product_path="$repo_root/src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll"
reference_dir=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
core_dir=/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0
metadata_library=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll
printf '%s\n' '84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f  /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll' 'dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48  artifacts/reference-extension-oracle/System.Xaml.dll' '1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713  artifacts/reference-extension-oracle/WindowsBase.dll' '68bce56d2402969d82ac77fbd2b2a54f55fda86ea060366e6ddb832353dab80a  artifacts/reference-extension-oracle/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg' | sha256sum --check > "$evidence_dir/pins.log"
for project in Metadata Probe; do
  dotnet build "validation/XamlDeferLoadAttribute/$project" -c Release -m:1 --nologo > "$evidence_dir/$project-build.log" 2>&1
done
dotnet build validation/XamlDeferLoadAttribute/FocusedTests -c Release -m:1 --nologo -p:SettingsAssemblyPath="$product_path" > "$evidence_dir/FocusedTests-build.log" 2>&1
dotnet build validation/ChangedCodeCoverage -c Release -m:1 --nologo --artifacts-path "$evidence_dir/gate-build" > "$evidence_dir/gate-build.log" 2>&1
metadata_tool=validation/XamlDeferLoadAttribute/Metadata/bin/Release/net10.0/Metadata.dll
probe_tool=validation/XamlDeferLoadAttribute/Probe/bin/Release/net10.0/Probe.dll
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/reference-metadata.json"
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/product-metadata.json" "$product_path"
for subject in reference product; do
  jq -S '.types' "$evidence_dir/$subject-metadata.json" > "$evidence_dir/$subject-shape.json"
done
diff -u "$evidence_dir/reference-shape.json" "$evidence_dir/product-shape.json" > "$evidence_dir/metadata-comparison.diff"
sha256sum "$probe_tool" > "$evidence_dir/compiled-caller-before.sha256"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" artifacts/reference-extension-oracle/System.Xaml.dll "$evidence_dir/oracle.json"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" "$product_path" "$evidence_dir/product.json"
sha256sum --check "$evidence_dir/compiled-caller-before.sha256" > "$evidence_dir/unchanged-caller.log"
for subject in oracle product; do
  jq -S '.rows' "$evidence_dir/$subject.json" > "$evidence_dir/$subject-rows.json"
done
diff -u "$evidence_dir/oracle-rows.json" "$evidence_dir/product-rows.json" > "$evidence_dir/runtime-comparison.diff"
dotnet validation/XamlDeferLoadAttribute/FocusedTests/bin/Release/net10.0/FocusedTests.dll --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$evidence_dir/coverage" > "$evidence_dir/test-run.log" 2>&1
dotnet "$evidence_dir/gate-build/bin/ChangedCodeCoverage/release/ChangedCodeCoverage.dll" --source-root "$repo_root" --report "$evidence_dir/coverage/coverage.cobertura.xml" --receipt "$evidence_dir/coverage/receipt.json" --file src/RPF.System.Xaml/Markup/XamlDeferLoadAttribute.cs
sha256sum "$product_path" "${product_path%.dll}.pdb" "$probe_tool" "$metadata_library" src/RPF.System.Xaml/Markup/XamlDeferLoadAttribute.cs Directory.Build.props Directory.Build.targets Directory.Packages.props build/WpfAssemblyIdentity.props validation/XamlDeferLoadAttribute/{Directory.Build.props,Directory.Build.targets,Probe/Program.cs,Probe/Probe.csproj,FocusedTests/Contracts.cs,FocusedTests/FocusedTests.csproj} > "$evidence_dir/provenance.sha256"
rg --files src/RPF.System.Xaml -g '*.cs' -g '!bin/**' -g '!obj/**' | sort | xargs sha256sum > "$evidence_dir/product-sources.sha256"
sha256sum tools/GenerateWpfEventApi.cs schema/wpf-events.json src/RPF.System.Xaml/obj/Release/net10.0/WpfEventApi.g.cs src/RPF.System.Xaml/obj/project.assets.json > "$evidence_dir/generation-dependencies.sha256"
git rev-parse HEAD > "$evidence_dir/baseline.txt"
dotnet --info > "$evidence_dir/dotnet-info.log"
printf '%s\n' 'Managed constructor/property/AttributeUsage contract only. Genuine Microsoft win-x64 runtime IL executes with COMPlus_ReadyToRun=0 on Linux. No native WPF, XAML loading, parser, loader activation, or rendering claim.' > "$evidence_dir/scope.txt"
printf 'Evidence: %s\n' "$evidence_dir"
