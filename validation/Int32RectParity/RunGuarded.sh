#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
export COMPlus_ReadyToRun=0
actor=$(realpath "${1:?released root-built actor directory required}")
task=$PWD/validation/Int32RectParity
records=$task/records
runner=$task/bin/actor-execution
mkdir -p "$task/Genuine/bin/Release/net10.0"
gzip -dc "$records/frozen-caller.dll.gz" > "$task/Genuine/bin/Release/net10.0/Int32RectParity.Genuine.dll"
gzip -dc "$records/frozen-caller.pdb.gz" > "$task/Genuine/bin/Release/net10.0/Int32RectParity.Genuine.pdb"
sha256sum --check "$records/frozen-source.sha256"
sha256sum --check "$records/frozen-caller.sha256"
sha256sum --check "$records/frozen-validation.sha256"
dotnet build "$task/FocusedTests" -c Release -p:ProductRoot="$actor" > "$records/actor-focused-build.txt" 2>&1
dotnet build "$task/Prelaunch" -c Release > "$records/actor-prelaunch-build.txt" 2>&1
mkdir -p "$runner"
cp -a "$task/FocusedTests/bin/Release/net10.0/." "$runner/"
cp -a "$actor/." "$runner/"
dotnet "$task/Prelaunch/bin/Release/net10.0/Prelaunch.dll" "$actor" "$runner" "$task/Genuine/bin/Release/net10.0/Int32RectParity.Genuine.dll" "$records" --coverage --coverage-output-format cobertura --coverage-output "$records/coverage.cobertura.xml" > "$records/actor-tests.txt" 2>&1
dotnet "$task/Metadata/bin/Release/net10.0/Metadata.dll" "$actor/RPF.WindowsBase.dll" > "$records/actor-metadata.json"
dotnet "$task/Metadata/bin/Release/net10.0/Metadata.dll" --compare "$records/reference-metadata.json" "$records/actor-metadata.json" "$records/actor" > "$records/actor-contract.txt"
dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$PWD" --report "$records/coverage.cobertura.xml" --manifest "$records/coverage-manifest.json" --receipt "$records/coverage-receipt.json" > "$records/coverage-gate.txt"
sha256sum --check "$records/frozen-source.sha256" > "$records/post-source.txt"
sha256sum --check "$records/frozen-caller.sha256" > "$records/post-caller.txt"
sha256sum --check "$records/frozen-validation.sha256" > "$records/post-validation.txt"
cat "$records/actor-tests.txt" "$records/actor-contract.txt" "$records/coverage-gate.txt"
