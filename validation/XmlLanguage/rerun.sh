#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the frozen root-built actor directory}")
record_name=${2:-actor}
record_prefix=$PWD/validation/XmlLanguage/records/$record_name
execution_dir=$PWD/validation/XmlLanguage/bin/$record_name-execution
export DOTNET_PROCESSOR_COUNT=2 DOTNET_ROOT=/workspace/toolchains/dotnet NUGET_PACKAGES=/workspace/toolchains/nuget
dotnet_cmd=$DOTNET_ROOT/dotnet
sha256sum -c validation/XmlLanguage/records/frozen-source.sha256
sha256sum -c validation/XmlLanguage/records/frozen-caller.sha256
"$dotnet_cmd" build validation/XmlLanguage/Metadata -c Release -m:1 > "$record_prefix-metadata-build.txt" 2>&1
"$dotnet_cmd" build validation/XmlLanguage/RunEvidence -c Release -m:1 > "$record_prefix-evidence-build.txt" 2>&1
"$dotnet_cmd" validation/XmlLanguage/Metadata/bin/Release/net10.0/Metadata.dll /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll > "$record_prefix-canonical-metadata.json"
"$dotnet_cmd" build validation/XmlLanguage/FocusedTests -c Release -m:1 -p:ProductRoot="$actor_dir" > "$record_prefix-focused-build.txt" 2>&1
mkdir -p "$execution_dir"
cp -a validation/XmlLanguage/FocusedTests/bin/Release/net10.0/. "$execution_dir"/
cp -a "$actor_dir"/. "$execution_dir"/
"$dotnet_cmd" validation/XmlLanguage/RunEvidence/bin/Release/net10.0/RunEvidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-plain" > "$record_prefix-plain.txt" 2>&1
"$dotnet_cmd" validation/XmlLanguage/RunEvidence/bin/Release/net10.0/RunEvidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-coverage" --coverage --coverage-output "$record_prefix-coverage.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-coverage.txt" 2>&1
"$dotnet_cmd" artifacts/content-focus-validation-v3/CoverageGate/ChangedCodeCoverage.dll --report "$record_prefix-coverage.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$PWD" --manifest validation/XmlLanguage/records/coverage-manifest.json
"$dotnet_cmd" validation/XmlLanguage/Metadata/bin/Release/net10.0/Metadata.dll "$actor_dir/PresentationCore.dll" > "$record_prefix-metadata.json"
"$dotnet_cmd" run --file validation/XmlLanguage/CompareMetadata.cs -- "$record_prefix-canonical-metadata.json" "$record_prefix-metadata.json" > "$record_prefix-metadata-comparison.json"
gzip -c "$record_prefix-coverage.cobertura.xml" > "$record_prefix-coverage.cobertura.xml.gz"
sha256sum -c validation/XmlLanguage/records/frozen-source.sha256
sha256sum -c validation/XmlLanguage/records/frozen-caller.sha256
