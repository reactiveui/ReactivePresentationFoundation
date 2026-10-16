#!/usr/bin/env bash
set -u
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
root=/workspace/ReactivePresentationFoundation
out="$root/artifacts/invalidate-property-root/current9f3"
for phase in before after; do
 runtime="$out/$phase-runtime"
 dotnet build "$root/validation/DependencyInvalidation/SourceSdk/SourceSdk.csproj" -c Release -m:1 -nr:false -v:normal -p:UseSharedCompilation=false -warnaserror "-p:RpfRepositoryRoot=$root" "-p:ProductDirectory=$runtime" "-p:RpfRuntimeDirectory=$runtime" "-p:RPFCompilerPath=$root/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll" > "$out/sdk-$phase.stdout.txt" 2> "$out/sdk-$phase.stderr.txt"
 result=$?
 printf '%s\n' "$result" > "$out/sdk-$phase.exit"
 case "$phase" in before) [ "$result" -eq 1 ] || exit 1 ;; after) [ "$result" -eq 0 ] || exit 1 ;; esac
done
install -m 0644 "$root/validation/DependencyInvalidation/SourceSdk/bin/Release/net10.0/DependencyInvalidation.SourceSdk.dll" "$out/after-runtime/RootSdk.dll" || exit 1
sha256sum -c "$out/early-source-import.sha256" > "$out/source-after-check.txt" || exit 1
