#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the frozen actual actor directory}")
execution_dir=$(realpath -m "${2:?Pass an isolated execution directory}")
record_prefix=$PWD/validation/FigureLength/records/root-coverage
mkdir -p "$execution_dir"
cp "$actor_dir"/* "$execution_dir"/
export FIGURE_LENGTH_ORACLE=$PWD/validation/FigureLength/records/oracle.json
export FIGURE_LENGTH_CALLER=$PWD/validation/FigureLength/Genuine/bin/Debug/net10.0/FigureLength.ReferenceCalls.dll
sha256sum -c validation/FigureLength/records/frozen-caller.sha256
/workspace/toolchains/dotnet/dotnet validation/FigureLength/Evidence/bin/Debug/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$PWD/validation/FigureLength/FocusedTests/bin/Debug/net10.0/FocusedTests.dll" "$record_prefix" --coverage --coverage-output "$record_prefix.cobertura.xml" --coverage-output-format cobertura
/workspace/toolchains/dotnet/dotnet artifacts/content-focus-validation-v3/CoverageGate/ChangedCodeCoverage.dll --report "$record_prefix.cobertura.xml" --receipt "$record_prefix-receipt.json" --source-root "$PWD" --manifest validation/FigureLength/records/coverage-manifest.json
