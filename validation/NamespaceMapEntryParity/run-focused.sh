#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
actor=$(realpath "$1")
run_name=${2:-worker-v20}
base="$PWD/validation/NamespaceMapEntryParity"
records="$base/records/$run_name"
runner="$PWD/artifacts/namespace-map-entry-$run_name/runner"
mkdir -p "$records" "$runner"
sha256sum -c "$base/records/frozen-source.sha256"
sha256sum -c "$base/records/frozen-caller.sha256"
cp "$base/records/genuine-public-oracle.json" "$records/genuine-public-oracle.json"
dotnet build "$base/FocusedTests" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:ProductRoot="$actor" -o "$runner" > "$records/test-build.txt"
for file in "$actor"/*.dll "$actor"/*.pdb; do cp "$file" "$runner/"; done
dotnet "$base/Metadata/bin/Release/net10.0/Metadata.dll" "$actor/PresentationFramework.dll" > "$records/actual-metadata.json"
dotnet "$base/Metadata/bin/Release/net10.0/Metadata.dll" compare "$base/records/canonical-metadata.json" "$records/actual-metadata.json" > "$records/metadata-comparison.json"
dotnet "$base/Prelaunch/bin/Release/net10.0/Prelaunch.dll" "$actor" "$runner" "$base/Genuine/bin/Release/net10.0/NamespaceMapEntryParity.Genuine.dll" "$records/prelaunch-manifest.json" /workspace/toolchains/dotnet/dotnet "$runner/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output "$records/coverage.cobertura.xml" --results-directory "$records" > "$records/test-run.txt" 2>&1
dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --report "$records/coverage.cobertura.xml" --source-root "$PWD" --file src/RPF.PresentationFramework/Markup/NamespaceMapEntry.cs --receipt "$records/coverage-receipt.json" > "$records/coverage-gate.txt"
dotnet "$base/Prelaunch/bin/Release/net10.0/Prelaunch.dll" verify "$records/prelaunch-manifest.json" > "$records/post-restore.txt"
sha256sum -c "$base/records/frozen-source.sha256" > "$records/source-restore.txt"
sha256sum -c "$base/records/frozen-caller.sha256" > "$records/caller-restore.txt"
gzip -n -f "$records/coverage.cobertura.xml" "$records/test-run.txt"
cat "$records/metadata-comparison.json" "$records/coverage-gate.txt" "$records/post-restore.txt"
