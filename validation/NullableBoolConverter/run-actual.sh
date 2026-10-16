#!/usr/bin/env bash
set -euo pipefail
repo_dir=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
cd "$repo_dir"
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
actor_dir=$(realpath "$1")
runner_dir=$(realpath -m "$2")
record_prefix=$(realpath -m "$3")
mkdir -p "$runner_dir" "$(dirname "$record_prefix")"
if [[ -n $(ls -A "$runner_dir") ]]; then
    echo "Use a fresh runner directory." >&2
    exit 2
fi
sha256sum -c validation/NullableBoolConverter/records/frozen-source.sha256
sha256sum -c validation/NullableBoolConverter/records/frozen-caller.sha256
for project in Metadata Probe Launcher; do
    dotnet build "validation/NullableBoolConverter/$project/$project.csproj" -c Release -m:1 --disable-build-servers > "$record_prefix-$project-build.log" 2>&1
done
dotnet build validation/NullableBoolConverter/FocusedTests/FocusedTests.csproj -c Release -m:1 --disable-build-servers -p:CandidateDir="$actor_dir" > "$record_prefix-focused-build.log" 2>&1
cp -a validation/NullableBoolConverter/FocusedTests/bin/Release/net10.0/. "$runner_dir/"
cp "$actor_dir"/*.dll "$actor_dir"/*.pdb "$runner_dir/"
dotnet validation/NullableBoolConverter/Metadata/bin/Release/net10.0/Metadata.dll "$actor_dir/PresentationFramework.dll" > "$record_prefix-metadata.json"
dotnet validation/NullableBoolConverter/Metadata/bin/Release/net10.0/Metadata.dll compare validation/NullableBoolConverter/records/canonical-metadata.json "$record_prefix-metadata.json" > "$record_prefix-metadata-comparison.json"
COMPlus_ReadyToRun=0 dotnet validation/NullableBoolConverter/Probe/bin/Release/net10.0/Probe.dll "$actor_dir" validation/NullableBoolConverter/Genuine/bin/Release/net10.0/NullableBoolConverter.Genuine.dll "$record_prefix-observations.json"
dotnet validation/NullableBoolConverter/Probe/bin/Release/net10.0/Probe.dll compare validation/NullableBoolConverter/records/genuine-public-oracle.json "$record_prefix-observations.json" > "$record_prefix-observation-comparison.json"
dotnet validation/NullableBoolConverter/Launcher/bin/Release/net10.0/Launcher.dll "$actor_dir" "$runner_dir" validation/NullableBoolConverter/Genuine/bin/Release/net10.0 "$record_prefix" --coverage --coverage-output "$record_prefix.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-run.log" 2>&1
dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --report "$record_prefix.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$repo_dir" --file src/RPF.PresentationFramework/NullableBoolConverter.cs
sha256sum -c validation/NullableBoolConverter/records/frozen-source.sha256
sha256sum -c validation/NullableBoolConverter/records/frozen-caller.sha256
gzip -n "$record_prefix.cobertura.xml" "$record_prefix"-*.log
