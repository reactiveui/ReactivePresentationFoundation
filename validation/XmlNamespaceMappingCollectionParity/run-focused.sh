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
sha256sum --check validation/XmlNamespaceMappingCollectionParity/records/worker/freeze.sha256 > "$records/prelaunch-freeze-check.txt"
caller="$runroot/canonical-caller"
mkdir -p "$caller"
for fixture in Genuine Inheritance; do
  for extension in dll pdb; do
    gzip -dc "validation/XmlNamespaceMappingCollectionParity/records/worker/frozen-caller/XmlNamespaceMappingCollectionParity.$fixture.$extension.gz" > "$caller/XmlNamespaceMappingCollectionParity.$fixture.$extension"
  done
done
for project in Oracle Metadata Launcher; do
  /workspace/toolchains/dotnet/dotnet build "validation/XmlNamespaceMappingCollectionParity/$project/$project.csproj" -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers > "$records/$project-build.txt" 2>&1
done
/workspace/toolchains/dotnet/dotnet validation/XmlNamespaceMappingCollectionParity/Oracle/bin/Release/net10.0/Oracle.dll artifacts/resource-reference-exception/oracle "$caller/XmlNamespaceMappingCollectionParity.Genuine.dll" "$records/genuine-runtime-identity.json" > "$records/genuine-oracle.json"
cmp validation/XmlNamespaceMappingCollectionParity/records/worker/genuine-public-oracle.json "$records/genuine-oracle.json"
/workspace/toolchains/dotnet/dotnet validation/XmlNamespaceMappingCollectionParity/Oracle/bin/Release/net10.0/Oracle.dll artifacts/resource-reference-exception/oracle "$caller/XmlNamespaceMappingCollectionParity.Inheritance.dll" "$records/genuine-inheritance-runtime-identity.json" > "$records/genuine-inheritance-oracle.json"
cmp validation/XmlNamespaceMappingCollectionParity/records/worker/genuine-inheritance-probe.json "$records/genuine-inheritance-oracle.json"
/workspace/toolchains/dotnet/dotnet build validation/XmlNamespaceMappingCollectionParity/FocusedTests/FocusedTests.csproj -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:CandidateDir="$actor" -p:CanonicalCallerDir="$caller" > "$records/focused-build.txt" 2>&1
cp -a validation/XmlNamespaceMappingCollectionParity/FocusedTests/bin/Release/net10.0/. "$runroot/runner/"
cp -a "$actor/." "$runroot/runner/"
XML_MAPPING_COLLECTION_OBSERVATIONS="$records/observations.json" /workspace/toolchains/dotnet/dotnet validation/XmlNamespaceMappingCollectionParity/Launcher/bin/Release/net10.0/Launcher.dll "$actor" "$runroot/runner" "$caller" "$records/actual" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$runroot/results" > "$records/focused-test.txt" 2>&1
/workspace/toolchains/dotnet/dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --source-root "$repo" --report "$runroot/results/coverage.cobertura.xml" --manifest validation/XmlNamespaceMappingCollectionParity/changed-lines.json --receipt "$records/coverage-receipt.json" > "$records/coverage-gate.txt"
/workspace/toolchains/dotnet/dotnet validation/XmlNamespaceMappingCollectionParity/Metadata/bin/Release/net10.0/Metadata.dll "$actor/PresentationFramework.dll" > "$records/metadata.json"
/workspace/toolchains/dotnet/dotnet validation/XmlNamespaceMappingCollectionParity/Metadata/bin/Release/net10.0/Metadata.dll --compare validation/XmlNamespaceMappingCollectionParity/records/worker/canonical-metadata.json "$records/metadata.json" > "$records/full-metadata-comparison.txt"
/workspace/toolchains/dotnet/dotnet validation/XmlNamespaceMappingCollectionParity/Metadata/bin/Release/net10.0/Metadata.dll --marker-proof "$actor/PresentationCore.dll" > "$records/marker-zero-executable-proof.json"
gzip -c "$runroot/results/coverage.cobertura.xml" > "$records/coverage.cobertura.xml.gz"
gzip -c "$records/observations.json" > "$records/observations.json.gz"
gzip -c "$records/focused-test.txt" > "$records/run.log.gz"
sha256sum --check validation/XmlNamespaceMappingCollectionParity/records/worker/freeze.sha256 > "$records/source-freeze-check.txt"
