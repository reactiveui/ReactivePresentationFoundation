#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the root-produced frozen actor directory}")
execution_dir=$PWD/validation/GridDefinitionValidation/bin/actor-execution
record_prefix=$PWD/validation/GridDefinitionValidation/records/actor-coverage
dotnet_cmd=/workspace/toolchains/dotnet/dotnet
mkdir -p "$execution_dir"
"$dotnet_cmd" build validation/GridDefinitionValidation/FocusedTests/FocusedTests.csproj -c Release -p:CandidateDir="$actor_dir" -o "$execution_dir" --nologo -v:q
cp "$actor_dir"/*.dll "$actor_dir"/*.pdb "$execution_dir"/
"$dotnet_cmd" validation/GridDefinitionValidation/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix" --coverage --coverage-output "$record_prefix.cobertura.xml" --coverage-output-format cobertura
"$dotnet_cmd" artifacts/content-focus-validation-v3/CoverageGate/ChangedCodeCoverage.dll --report "$record_prefix.cobertura.xml" --receipt "$record_prefix-receipt.json" --source-root "$PWD" --manifest validation/GridDefinitionValidation/records/coverage-manifest.json
