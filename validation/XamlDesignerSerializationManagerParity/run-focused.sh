#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
actor=$(realpath "$1")
run_name=${2:-worker-v24}
base="$PWD/validation/XamlDesignerSerializationManagerParity"
records="$base/records/$run_name"
runner="$PWD/artifacts/designer-manager-$run_name/runner"
trap 'if [[ -f "$records/FocusedTests-linux-net10.0-report.html" ]]; then rm -- "$records/FocusedTests-linux-net10.0-report.html"; fi' EXIT
mkdir -p "$records" "$runner"
mkdir -p "$base/Genuine/bin/Release/net10.0"
gzip -dc "$base/records/canonical-caller.dll.gz" > "$base/Genuine/bin/Release/net10.0/XamlDesignerSerializationManagerParity.Genuine.dll"
gzip -dc "$base/records/canonical-caller.pdb.gz" > "$base/Genuine/bin/Release/net10.0/XamlDesignerSerializationManagerParity.Genuine.pdb"
sha256sum -c "$base/records/frozen-source.sha256"
sha256sum -c "$base/records/frozen-caller.sha256"
dotnet build "$base/Metadata" -c Release -m:1 --disable-build-servers > "$records/metadata-build.txt"
dotnet build "$base/Prelaunch" -c Release -m:1 --disable-build-servers > "$records/prelaunch-build.txt"
cp "$base/records/genuine-public-oracle.json" "$records/genuine-public-oracle.json"
dotnet build "$base/FocusedTests" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:ProductRoot="$actor" -o "$runner" > "$records/test-build.txt"
for file in "$actor"/*.dll "$actor"/*.pdb; do cp "$file" "$runner/"; done
dotnet "$base/Metadata/bin/Release/net10.0/Metadata.dll" "$actor/PresentationFramework.dll" > "$records/actual-metadata.json"
dotnet "$base/Metadata/bin/Release/net10.0/Metadata.dll" compare "$base/records/canonical-metadata.json" "$records/actual-metadata.json" > "$records/metadata-comparison.json"
dotnet "$base/Metadata/bin/Release/net10.0/Metadata.dll" enum-proof "$actor/PresentationFramework.dll" > "$records/enum-executable-proof.json"
dotnet "$base/Prelaunch/bin/Release/net10.0/Prelaunch.dll" "$actor" "$runner" "$base/Genuine/bin/Release/net10.0/XamlDesignerSerializationManagerParity.Genuine.dll" "$records/prelaunch-manifest.json" /workspace/toolchains/dotnet/dotnet "$runner/FocusedTests.dll" --coverage --coverage-output-format cobertura --coverage-output "$records/coverage.cobertura.xml" --results-directory "$records" > "$records/test-run.txt" 2>&1
dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --report "$records/coverage.cobertura.xml" --source-root "$PWD" --file src/RPF.PresentationFramework/Markup/XamlDesignerSerializationManager.cs --receipt "$records/coverage-receipt.json" > "$records/coverage-gate.txt"
dotnet "$base/Prelaunch/bin/Release/net10.0/Prelaunch.dll" verify "$records/prelaunch-manifest.json" > "$records/post-restore.txt"
sha256sum -c "$base/records/frozen-source.sha256" > "$records/source-restore.txt"
sha256sum -c "$base/records/frozen-caller.sha256" > "$records/caller-restore.txt"
gzip -n -f "$records/coverage.cobertura.xml" "$records/test-run.txt"
cat "$records/metadata-comparison.json" "$records/coverage-gate.txt" "$records/post-restore.txt"
