#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the frozen root-built actor directory}")
record_name=${2:-actor}
record_prefix=$PWD/validation/MouseAction/records/$record_name
execution_dir=$PWD/validation/MouseAction/bin/$record_name-execution
export DOTNET_PROCESSOR_COUNT=2 DOTNET_ROOT=/workspace/toolchains/dotnet
export NUGET_PACKAGES=/workspace/toolchains/nuget
dotnet_cmd=$DOTNET_ROOT/dotnet
sha256sum -c validation/MouseAction/records/frozen-source.sha256
sha256sum -c validation/MouseAction/records/frozen-caller.sha256
export MOUSE_ACTION_CANONICAL_CALLER=$PWD/validation/MouseAction/Genuine/bin/Release/net10.0/MouseAction.Genuine.dll
export MOUSE_ACTION_CANONICAL_CALLER_SHA256=$(awk '$2 == "validation/MouseAction/Genuine/bin/Release/net10.0/MouseAction.Genuine.dll" {print $1}' validation/MouseAction/records/frozen-caller.sha256)
"$dotnet_cmd" build validation/MouseAction/FocusedTests -c Release -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:ProductRoot="$actor_dir" > "$record_prefix-focused-build.txt" 2>&1
mkdir -p "$execution_dir"
cp -a validation/MouseAction/FocusedTests/bin/Release/net10.0/. "$execution_dir"/
cp -a "$actor_dir"/. "$execution_dir"/
"$dotnet_cmd" validation/MouseAction/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-plain" > "$record_prefix-plain.txt" 2>&1
"$dotnet_cmd" validation/MouseAction/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-coverage" --coverage --coverage-output "$record_prefix-coverage.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-coverage.txt" 2>&1
"$dotnet_cmd" artifacts/content-focus-validation-v3/CoverageGate/ChangedCodeCoverage.dll --report "$record_prefix-coverage.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$PWD" --manifest validation/MouseAction/records/coverage-manifest.json
"$dotnet_cmd" validation/MouseAction/Probe/bin/Release/net10.0/Probe.dll "$actor_dir/PresentationCore.dll" > "$record_prefix-public-matrix.json"
"$dotnet_cmd" validation/MouseAction/Metadata/bin/Release/net10.0/Metadata.dll "$actor_dir/PresentationCore.dll" > "$record_prefix-public-metadata.json"
jq '[.records[] | {type,baseType,metadataFlags,attributes:[.attributes[]|{name,blobHex,constructorSignature:{owner:.constructorSignature.owner,name:.constructorSignature.name,ReturnType:.constructorSignature.ReturnType,parameters:.constructorSignature.parameters}}],constants,fields:[.fields[]|{name,flags,decodedType,attributes}],properties,methods:([.methods[]|{name,flags,decodedSignature,attributes,parameters}]|sort_by(.name))}]|sort_by(.type)' "$record_prefix-public-metadata.json" > "$record_prefix-normalized-metadata.json"
cmp validation/MouseAction/records/reference-normalized-sorted.json "$record_prefix-normalized-metadata.json"
printf '{"passed":true,"scope":"All MouseAction family public declarations, canonical 10.0.13 metadata; constructor signatures and custom attribute Type constructor blobs included"}\n' > "$record_prefix-metadata-comparison.json"
gzip -c "$record_prefix-coverage.cobertura.xml" > "$record_prefix-coverage.cobertura.xml.gz"
sha256sum -c validation/MouseAction/records/frozen-source.sha256
sha256sum -c validation/MouseAction/records/frozen-caller.sha256
