#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$PWD/artifacts/font-converters-composed-v6/actor
execution_dir=$PWD/artifacts/font-converters-composed-v6/fontweight-root-execution
record_prefix=$PWD/validation/FontWeightConverter/records/root-coverage
mkdir -p "$execution_dir"
cp "$actor_dir"/* "$execution_dir"/
/workspace/toolchains/dotnet/dotnet validation/FontWeightConverter/Evidence/bin/Debug/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$PWD/validation/FontWeightConverter/FocusedTests/bin/Debug/net10.0/FocusedTests.dll" "$record_prefix" --coverage --coverage-output "$record_prefix.cobertura.xml" --coverage-output-format cobertura
/workspace/toolchains/dotnet/dotnet artifacts/content-focus-validation-v3/CoverageGate/ChangedCodeCoverage.dll --report "$record_prefix.cobertura.xml" --receipt "$record_prefix-receipt.json" --source-root "$PWD" --manifest validation/FontWeightConverter/records/coverage-manifest.json
