#!/usr/bin/env bash
set -u
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
root=/workspace/ReactivePresentationFoundation
out="$root/artifacts/relative-source-root/current43de"
for phase in before after; do
 dotnet build "$root/validation/RelativeSource/SourceSdk/SourceSdk.csproj" -c Release -m:1 -nr:false -v:normal -p:UseSharedCompilation=false -p:RunAnalyzers=false -warnaserror "-p:CandidateRuntimeDirectory=$out/$phase-runtime" "-p:RpfRuntimeDirectory=$out/$phase-runtime" "-p:RPFCompilerPath=$root/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll" > "$out/sdk-$phase.stdout.txt" 2> "$out/sdk-$phase.stderr.txt"
 result=$?
 printf '%s\n' "$result" > "$out/sdk-$phase.exit"
 case "$phase" in before) [ "$result" -eq 1 ] || exit 1 ;; after) [ "$result" -eq 0 ] || exit 1 ;; esac
done
install -m 0644 "$root/validation/RelativeSource/SourceSdk/bin/Release/net10.0/SourceSdk.dll" "$out/after-runtime/RootSdk.dll" || exit 1
sha256sum -c "$out/early-source-import.sha256" > "$out/source-after-check.txt" || exit 1
