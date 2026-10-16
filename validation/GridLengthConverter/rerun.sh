#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$PWD/artifacts/presentation-converters-composed-v5/actor
execution_dir=$PWD/artifacts/presentation-converters-composed-v5/gridlength-root-execution
record_prefix=$PWD/validation/GridLengthConverter/records/root-coverage
mkdir -p "$execution_dir"
cp "$actor_dir"/* "$execution_dir"/
export GRID_LENGTH_ORACLE=$PWD/validation/GridLengthConverter/records/oracle.json
/workspace/toolchains/dotnet/dotnet validation/GridLengthConverter/Evidence/bin/Debug/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$PWD/validation/GridLengthConverter/FocusedTests/bin/Debug/net10.0/FocusedTests.dll" "$record_prefix" --coverage --coverage-output "$record_prefix.cobertura.xml" --coverage-output-format cobertura
/workspace/toolchains/dotnet/dotnet artifacts/content-focus-validation-v3/CoverageGate/ChangedCodeCoverage.dll --report "$record_prefix.cobertura.xml" --receipt "$record_prefix-receipt.json" --source-root "$PWD" --manifest validation/GridLengthConverter/records/coverage-manifest.json
