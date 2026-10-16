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
for project in Genuine Oracle Metadata Launcher; do
  /workspace/toolchains/dotnet/dotnet build "validation/SizeConversionParity/$project/$project.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$records/$project-build.txt" 2>&1
done
/workspace/toolchains/dotnet/dotnet validation/SizeConversionParity/Oracle/bin/Release/net10.0/Oracle.dll artifacts/reference-extension-oracle validation/SizeConversionParity/Genuine/bin/Release/net10.0/SizeConversionParity.Genuine.dll "$records/genuine-runtime-identity.json" > "$records/genuine-oracle.json"
cmp validation/SizeConversionParity/records/worker/genuine-public-oracle.json "$records/genuine-oracle.json"
/workspace/toolchains/dotnet/dotnet build validation/SizeConversionParity/FocusedTests/FocusedTests.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:CandidateDir="$actor" > "$records/focused-build.txt" 2>&1
cp -a validation/SizeConversionParity/FocusedTests/bin/Release/net10.0/. "$runroot/runner/"
cp -a "$actor/." "$runroot/runner/"
SIZE_OBSERVATIONS="$records/observations.json" /workspace/toolchains/dotnet/dotnet validation/SizeConversionParity/Launcher/bin/Release/net10.0/Launcher.dll "$actor" "$runroot/runner" validation/SizeConversionParity/Genuine/bin/Release/net10.0 "$records/actual" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$runroot/results" > "$records/focused-test.txt"
/workspace/toolchains/dotnet/dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$repo" --report "$runroot/results/coverage.cobertura.xml" --manifest validation/SizeConversionParity/changed-lines.json --receipt "$records/coverage-receipt.json" > "$records/coverage-gate.txt"
/workspace/toolchains/dotnet/dotnet validation/SizeConversionParity/Metadata/bin/Release/net10.0/Metadata.dll "$actor/RPF.WindowsBase.dll" > "$records/metadata.json"
/workspace/toolchains/dotnet/dotnet validation/SizeConversionParity/Metadata/bin/Release/net10.0/Metadata.dll --compare-conversions validation/SizeConversionParity/records/worker/canonical-metadata.json "$records/metadata.json" "$records/conversions" > "$records/conversions-metadata-comparison.txt"
/workspace/toolchains/dotnet/dotnet validation/SizeConversionParity/Metadata/bin/Release/net10.0/Metadata.dll --compare validation/SizeConversionParity/records/worker/canonical-metadata.json "$records/metadata.json" "$records/full" > "$records/full-metadata-comparison.txt" || test "$?" = 1
gzip -c "$runroot/results/coverage.cobertura.xml" > "$records/coverage.cobertura.xml.gz"
gzip -c "$records/observations.json" > "$records/observations.json.gz"
gzip -c "$records/focused-test.txt" > "$records/run.log.gz"
sha256sum --check validation/SizeConversionParity/records/worker/freeze.sha256 > "$records/source-freeze-check.txt"
