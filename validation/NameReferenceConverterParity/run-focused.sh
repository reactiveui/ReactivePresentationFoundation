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
sha256sum --check validation/NameReferenceConverterParity/records/worker/freeze.sha256 > "$records/prelaunch-freeze-check.txt"
caller="$runroot/canonical-caller"
mkdir -p "$caller"
for extension in dll pdb; do
  gzip -dc "validation/NameReferenceConverterParity/records/worker/frozen-caller/NameReferenceConverterParity.Genuine.$extension.gz" > "$caller/NameReferenceConverterParity.Genuine.$extension"
done
for project in Oracle Metadata Launcher; do
  /workspace/toolchains/dotnet/dotnet build "validation/NameReferenceConverterParity/$project/$project.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$records/$project-build.txt" 2>&1
done
/workspace/toolchains/dotnet/dotnet validation/NameReferenceConverterParity/Oracle/bin/Release/net10.0/Oracle.dll artifacts/reference-extension-oracle "$caller/NameReferenceConverterParity.Genuine.dll" "$records/genuine-runtime-identity.json" > "$records/genuine-oracle.json"
cmp validation/NameReferenceConverterParity/records/worker/genuine-public-oracle.json "$records/genuine-oracle.json"
/workspace/toolchains/dotnet/dotnet build validation/NameReferenceConverterParity/FocusedTests/FocusedTests.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:CandidateDir="$actor" -p:CanonicalCallerDir="$caller" > "$records/focused-build.txt" 2>&1
cp -a validation/NameReferenceConverterParity/FocusedTests/bin/Release/net10.0/. "$runroot/runner/"
cp -a "$actor/." "$runroot/runner/"
NAME_REFERENCE_CONVERTER_OBSERVATIONS="$records/observations.json" /workspace/toolchains/dotnet/dotnet validation/NameReferenceConverterParity/Launcher/bin/Release/net10.0/Launcher.dll "$actor" "$runroot/runner" "$caller" "$records/actual" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$runroot/results" > "$records/focused-test.txt" 2>&1
/workspace/toolchains/dotnet/dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$repo" --report "$runroot/results/coverage.cobertura.xml" --manifest validation/NameReferenceConverterParity/changed-lines.json --receipt "$records/coverage-receipt.json" > "$records/coverage-gate.txt"
/workspace/toolchains/dotnet/dotnet validation/NameReferenceConverterParity/Metadata/bin/Release/net10.0/Metadata.dll "$actor/System.Xaml.dll" > "$records/metadata.json"
/workspace/toolchains/dotnet/dotnet validation/NameReferenceConverterParity/Metadata/bin/Release/net10.0/Metadata.dll --compare validation/NameReferenceConverterParity/records/worker/canonical-metadata.json "$records/metadata.json" > "$records/full-metadata-comparison.txt"
gzip -c "$runroot/results/coverage.cobertura.xml" > "$records/coverage.cobertura.xml.gz"
gzip -c "$records/observations.json" > "$records/observations.json.gz"
gzip -c "$records/focused-test.txt" > "$records/run.log.gz"
sha256sum --check validation/NameReferenceConverterParity/records/worker/freeze.sha256 > "$records/source-freeze-check.txt"
