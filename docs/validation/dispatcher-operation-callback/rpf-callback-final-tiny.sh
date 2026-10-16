#!/usr/bin/env bash
set -euo pipefail
cd /tmp/rpf-dispatcher-operation-callback
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=30000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
gate=$PWD/artifacts/dispatcher-operation-callback/composed
for actor in SourceSdk Measurements Lifetime Compare; do
 set +e
 dotnet build "validation/DispatcherOperationCallback/$actor/$actor.csproj" -c Release --no-restore -p:UseSharedCompilation=false -p:BuildProjectReferences=false -p:ProductDirectory="$gate/products" -p:RpfRuntimeDirectory="$gate/products" -p:RPFCompilerPath=/workspace/ReactivePresentationFoundation/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll -warnaserror > "$gate/$actor-build.txt" 2>&1
 status=$?
 set -e
 printf '%s\n' "$status" > "$gate/$actor-build.exit"
 tail -5 "$gate/$actor-build.txt"
 test "$status" -eq 0
done
set +e
dotnet validation/DispatcherOperationCallback/Metadata/bin/Release/net11.0/Metadata.dll "$gate/products" > "$gate/metadata.jsonl" 2> "$gate/metadata.stderr.txt"
status=$?
set -e
printf '%s\n' "$status" > "$gate/metadata.exit"
test "$status" -eq 0
set +e
dotnet validation/DispatcherOperationCallback/Compare/bin/Release/net10.0/Compare.dll "$gate/metadata.jsonl" "$gate/TypeForwarders-before.cs" src/RPF.WindowsBase.Facade/TypeForwarders.cs /tmp/rpf-visual-ancestry-root/products/WindowsBase.dll "$gate/products/WindowsBase.dll" > "$gate/metadata-comparison.json" 2> "$gate/metadata-comparison.stderr.txt"
status=$?
set -e
printf '%s\n' "$status" > "$gate/metadata-comparison.exit"
test "$status" -eq 0
sha256sum -c artifacts/dispatcher-operation-callback/p2-before/caller-frozen003.sha256 > "$gate/caller-after-build-check.txt"
