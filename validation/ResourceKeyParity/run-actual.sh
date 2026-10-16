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
sha256sum -c validation/ResourceKeyParity/records/frozen-source.sha256
dotnet build validation/ResourceKeyParity/Oracle.csproj -c Release -m:1 --disable-build-servers > "$record_prefix-Oracle-build.log" 2>&1
for project in Genuine Launcher Metadata; do
    dotnet build "validation/ResourceKeyParity/$project/$project.csproj" -c Release -m:1 --disable-build-servers > "$record_prefix-$project-build.log" 2>&1
done
sha256sum -c validation/ResourceKeyParity/records/frozen-caller.sha256
dotnet build validation/ResourceKeyParity/FocusedTests/FocusedTests.csproj -c Release -m:1 --disable-build-servers -p:CandidateDir="$actor_dir" > "$record_prefix-focused-build.log" 2>&1
cp -a validation/ResourceKeyParity/FocusedTests/bin/Release/net10.0/. "$runner_dir/"
cp validation/ResourceKeyParity/Genuine/bin/Release/net10.0/ResourceKeyParity.Genuine.dll validation/ResourceKeyParity/Genuine/bin/Release/net10.0/ResourceKeyParity.Genuine.pdb "$runner_dir/"
cp "$actor_dir"/*.dll "$actor_dir"/*.pdb "$runner_dir/"
dotnet validation/ResourceKeyParity/Metadata/bin/Release/net10.0/Metadata.dll "$actor_dir/PresentationFramework.dll" > "$record_prefix-candidate-metadata.json"
dotnet validation/ResourceKeyParity/Metadata/bin/Release/net10.0/Metadata.dll compare validation/ResourceKeyParity/records/canonical-metadata.json "$record_prefix-candidate-metadata.json" > "$record_prefix-metadata-comparison.json"
COMPlus_ReadyToRun=0 dotnet validation/ResourceKeyParity/bin/Release/net10.0/Oracle.dll artifacts/resource-reference-exception/oracle validation/ResourceKeyParity/Genuine/bin/Release/net10.0/ResourceKeyParity.Genuine.dll > "$record_prefix-genuine-oracle.log"
dotnet validation/ResourceKeyParity/Launcher/bin/Release/net10.0/Launcher.dll "$actor_dir" "$runner_dir" validation/ResourceKeyParity/Genuine/bin/Release/net10.0 "$record_prefix" --coverage --coverage-output "$record_prefix.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-run.log" 2>&1
dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --report "$record_prefix.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$repo_dir" --file src/RPF.PresentationFramework/ResourceKey.cs
gzip -n "$record_prefix.cobertura.xml" "$record_prefix"-*.log
