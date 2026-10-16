#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
export COMPlus_ReadyToRun=0
repo=/workspace/ReactivePresentationFoundation
actor=$(realpath "$1")
runroot=$(realpath -m "$2")
records=$(realpath -m "$3")
mkdir -p "$runroot/runner" "$records"
cd "$repo"
sha256sum --check validation/PropertyGroupDescriptionParity/records/worker/freeze.sha256 > "$records/prelaunch-freeze-check.txt"
caller="$runroot/canonical-caller"
mkdir -p "$caller"
for extension in dll pdb; do
  gzip -dc "validation/PropertyGroupDescriptionParity/records/worker/frozen-caller/PropertyGroupDescriptionParity.Genuine.$extension.gz" > "$caller/PropertyGroupDescriptionParity.Genuine.$extension"
done
for project in Oracle Metadata Launcher; do
  /workspace/toolchains/dotnet/dotnet build "validation/PropertyGroupDescriptionParity/$project/$project.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$records/$project-build.txt" 2>&1
done
/workspace/toolchains/dotnet/dotnet validation/PropertyGroupDescriptionParity/Oracle/bin/Release/net10.0/Oracle.dll artifacts/resource-reference-exception/oracle "$caller/PropertyGroupDescriptionParity.Genuine.dll" "$records/genuine-runtime-identity.json" "$records/genuine-exception-details.json" > "$records/genuine-oracle.json"
cmp validation/PropertyGroupDescriptionParity/records/worker/genuine-public-oracle.json "$records/genuine-oracle.json"
/workspace/toolchains/dotnet/dotnet build validation/PropertyGroupDescriptionParity/FocusedTests/FocusedTests.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:CandidateDir="$actor" -p:CanonicalCallerDir="$caller" > "$records/focused-build.txt" 2>&1
cp -a validation/PropertyGroupDescriptionParity/FocusedTests/bin/Release/net10.0/. "$runroot/runner/"
cp -a "$actor/." "$runroot/runner/"
PROPERTY_GROUP_OBSERVATIONS="$records/observations.json" /workspace/toolchains/dotnet/dotnet validation/PropertyGroupDescriptionParity/Launcher/bin/Release/net10.0/Launcher.dll "$actor" "$runroot/runner" "$caller" "$records/actual" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$runroot/results" > "$records/focused-test.txt" 2>&1
/workspace/toolchains/dotnet/dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$repo" --report "$runroot/results/coverage.cobertura.xml" --manifest validation/PropertyGroupDescriptionParity/changed-lines.json --receipt "$records/coverage-receipt.json" > "$records/coverage-gate.txt"
/workspace/toolchains/dotnet/dotnet validation/PropertyGroupDescriptionParity/Metadata/bin/Release/net10.0/Metadata.dll "$actor/PresentationFramework.dll" > "$records/metadata.json"
/workspace/toolchains/dotnet/dotnet validation/PropertyGroupDescriptionParity/Metadata/bin/Release/net10.0/Metadata.dll --compare validation/PropertyGroupDescriptionParity/records/worker/canonical-metadata.json "$records/metadata.json" > "$records/full-metadata-comparison.txt"
gzip -nc "$runroot/results/coverage.cobertura.xml" > "$records/coverage.cobertura.xml.gz"
gzip -nc "$records/observations.json" > "$records/observations.json.gz"
gzip -nc "$records/focused-test.txt" > "$records/run.log.gz"
gzip -nc "$records/genuine-exception-details.json" > "$records/genuine-exception-details.json.gz"
sha256sum --check validation/PropertyGroupDescriptionParity/records/worker/freeze.sha256 > "$records/source-freeze-check.txt"
