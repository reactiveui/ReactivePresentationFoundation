#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
repo_root=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_root"
evidence_dir=${1:-$(mktemp -d "$repo_root/artifacts/xaml-xml-writer-settings-XXXXXX")}
mkdir -p "$evidence_dir"
evidence_dir=$(realpath "$evidence_dir")
actor_path=${2:-$repo_root/src/RPF.System.Xaml/bin/Release/net10.0/System.Xaml.dll}
actor_path=$(realpath "$actor_path")
reference_dir=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
core_dir=/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0
metadata_library=/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll
oracle_path="$repo_root/artifacts/reference-extension-oracle/System.Xaml.dll"
sha256sum --check validation/XamlXmlWriterSettings/records/source-freeze.sha256 > "$evidence_dir/source-freeze-check.txt"
sha256sum src/RPF.System.Xaml/XamlXmlWriterSettings.cs "$actor_path" "${actor_path%.dll}.pdb" "$reference_dir/System.Xaml.dll" "$oracle_path" > "$evidence_dir/inputs-before.sha256"
for project in Metadata Caller Probe FocusedTests; do
  dotnet build "validation/XamlXmlWriterSettings/$project" -c Release -m:1 -p:UseSharedCompilation=false -p:BuildProjectReferences=false -p:ActorAssemblyPath="$actor_path" --nologo > "$evidence_dir/$project-build.log" 2>&1
done
sha256sum --check validation/XamlXmlWriterSettings/records/oracle-inputs.sha256 > "$evidence_dir/oracle-caller-unchanged.txt"
metadata_tool=validation/XamlXmlWriterSettings/Metadata/bin/Release/net10.0/Metadata.dll
probe_tool=validation/XamlXmlWriterSettings/Probe/bin/Release/net10.0/Probe.dll
caller=validation/XamlXmlWriterSettings/Caller/bin/Release/net10.0/XamlXmlWriterSettings.CanonicalCaller.dll
sha256sum "$caller" > "$evidence_dir/caller-before.sha256"
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/reference-metadata.json"
dotnet "$metadata_tool" "$reference_dir" "$core_dir" "$metadata_library" "$evidence_dir/actor-metadata.json" "$actor_path"
for subject in reference actor; do
  jq -S '.types' "$evidence_dir/$subject-metadata.json" > "$evidence_dir/$subject-shape.json"
done
diff -u "$evidence_dir/reference-shape.json" "$evidence_dir/actor-shape.json" > "$evidence_dir/metadata-comparison.diff"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" "$oracle_path" "$caller" "$evidence_dir/oracle.json"
COMPlus_ReadyToRun=0 dotnet "$probe_tool" "$actor_path" "$caller" "$evidence_dir/actor.json"
for subject in oracle actor; do
  jq -S 'del(.sha256, .identity)' "$evidence_dir/$subject.json" > "$evidence_dir/$subject-observations.json"
done
diff -u "$evidence_dir/oracle-observations.json" "$evidence_dir/actor-observations.json" > "$evidence_dir/runtime-comparison.diff"
sha256sum --check "$evidence_dir/caller-before.sha256" > "$evidence_dir/caller-after-check.txt"
runner_dir="$repo_root/validation/XamlXmlWriterSettings/FocusedTests/bin/Release/net10.0"
runner_actor="$runner_dir/System.Xaml.dll"
runner_pdb="$runner_dir/System.Xaml.pdb"
cmp "$actor_path" "$runner_actor"
cmp "${actor_path%.dll}.pdb" "$runner_pdb"
sha256sum "$runner_actor" "$runner_pdb" > "$evidence_dir/runner-before.sha256"
export XAML_XML_WRITER_SETTINGS_EXPECTED_PATH="$runner_actor"
export XAML_XML_WRITER_SETTINGS_EXPECTED_MVID
XAML_XML_WRITER_SETTINGS_EXPECTED_MVID=$(jq -r '.identity.mvid' "$evidence_dir/actor.json")
export XAML_XML_WRITER_SETTINGS_RUNTIME_RECEIPTS="$evidence_dir/runtime-guards"
mkdir -p "$XAML_XML_WRITER_SETTINGS_RUNTIME_RECEIPTS"
jq -n --arg path "$XAML_XML_WRITER_SETTINGS_EXPECTED_PATH" --arg mvid "$XAML_XML_WRITER_SETTINGS_EXPECTED_MVID" '{path: $path, mvid: $mvid}' > "$evidence_dir/expected-runner.json"
test_status=0
dotnet "$runner_dir/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$evidence_dir/coverage" > "$evidence_dir/focused-tests.log" 2>&1 || test_status=$?
cmp "$actor_path" "$runner_actor"
cmp "${actor_path%.dll}.pdb" "$runner_pdb"
sha256sum --check "$evidence_dir/runner-before.sha256" > "$evidence_dir/runner-after-check.txt"
sha256sum --check "$evidence_dir/inputs-before.sha256" > "$evidence_dir/inputs-after-check.txt"
test "$test_status" -eq 0
dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$repo_root" --report "$evidence_dir/coverage/coverage.cobertura.xml" --receipt "$evidence_dir/coverage/receipt.json" --file src/RPF.System.Xaml/XamlXmlWriterSettings.cs
printf 'Evidence: %s\n' "$evidence_dir"
