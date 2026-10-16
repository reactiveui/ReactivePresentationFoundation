#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
actor_dir=${1:?frozen actor directory required}
prefix=${2:?unique evidence prefix required}
runner_dir=${3:?isolated actor runner directory required}
mkdir -p "$runner_dir" "$(dirname "$prefix")"
cp "$actor_dir"/*.dll "$actor_dir"/*.pdb "$runner_dir"/
cp validation/PointConversionParity/Caller/bin/Release/net11.0/PointConversionParity.Caller.{dll,pdb} "$runner_dir"/
/workspace/toolchains/dotnet/dotnet validation/PointConversionParity/Prelaunch/bin/Release/net11.0/Prelaunch.dll "$actor_dir" "$runner_dir" "$PWD/validation/PointConversionParity/Caller/bin/Release/net11.0/PointConversionParity.Caller.dll" "$PWD/validation/PointConversionParity/FocusedTests/bin/Release/net11.0/FocusedTests.dll" "$PWD/validation/PointConversionParity/records/genuine.json" "$prefix" --coverage --coverage-output "$prefix.cobertura.xml" --coverage-output-format cobertura
/workspace/toolchains/dotnet/dotnet validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --report "$prefix.cobertura.xml" --receipt "$prefix-coverage-receipt.json" --source-root "$PWD" --manifest validation/PointConversionParity/records/coverage-manifest.json
/workspace/toolchains/dotnet/dotnet validation/PointConversionParity/Metadata/bin/Release/net10.0/MetadataReader.dll /workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/WindowsBase.dll artifacts/reference-extension-oracle/WindowsBase.dll "$actor_dir/RPF.WindowsBase.dll" > "$prefix-public-metadata.json"
/workspace/toolchains/dotnet/dotnet validation/PointConversionParity/MetadataCompare/bin/Release/net11.0/MetadataCompare.dll "$prefix-public-metadata.json" > "$prefix-metadata-compare.json"
