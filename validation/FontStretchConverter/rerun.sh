#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the frozen root-built actor directory}")
record_prefix=$PWD/validation/FontStretchConverter/records/actor
execution_dir=$PWD/validation/FontStretchConverter/bin/actor-execution
export DOTNET_ROOT=/workspace/toolchains/dotnet
export NUGET_PACKAGES=/workspace/toolchains/nuget
dotnet_cmd=$DOTNET_ROOT/dotnet
sha256sum -c validation/FontStretchConverter/records/frozen-source.sha256
sha256sum -c validation/FontStretchConverter/records/frozen-caller.sha256
"$dotnet_cmd" build validation/FontStretchConverter/FocusedTests -c Release -m:1 -p:ProductRoot="$actor_dir" > "$record_prefix-focused-build.txt" 2>&1
mkdir -p "$execution_dir"
cp -a validation/FontStretchConverter/FocusedTests/bin/Release/net10.0/. "$execution_dir"/
cp -a "$actor_dir"/. "$execution_dir"/
"$dotnet_cmd" validation/FontStretchConverter/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-plain" > "$record_prefix-plain.txt" 2>&1
"$dotnet_cmd" validation/FontStretchConverter/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-coverage" --coverage --coverage-output "$record_prefix-coverage.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-coverage.txt" 2>&1
"$dotnet_cmd" artifacts/content-focus-validation-v3/CoverageGate/ChangedCodeCoverage.dll --report "$record_prefix-coverage.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$PWD" --manifest validation/FontStretchConverter/records/coverage-manifest.json
"$dotnet_cmd" validation/FontStretchConverter/Probe/bin/Release/net10.0/Probe.dll "$actor_dir/PresentationCore.dll" > "$record_prefix-public-matrix.json"
