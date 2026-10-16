#!/usr/bin/env bash
set -u
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
root=/workspace/ReactivePresentationFoundation
out="$root/artifacts/iquery-ambient-root"
before="$out/before-runtime"
after="$out/after-runtime"
run() {
 local label="$1" expected="$2"
 shift 2
 "$@" >"$out/$label.stdout.txt" 2>"$out/$label.stderr.txt"
 local actual=$?
 printf '%s\n' "$actual" >"$out/$label.exit"
 [ "$actual" -eq "$expected" ]
}
compiler="$root/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll"
flags=(-c Release -m:1 -nr:false -v:normal -p:UseSharedCompilation=false -warnaserror "-p:RPFCompilerPath=$compiler")
forwarding="$root/validation/IQueryAmbient/Forwarding/SourceSdk/SourceSdk.csproj"
run forwarding-before 1 dotnet build "$forwarding" "${flags[@]}" "-p:CandidateRuntimeDirectory=$before" "-p:RpfRuntimeDirectory=$before" || exit 1
run forwarding-after 0 dotnet build "$forwarding" "${flags[@]}" "-p:CandidateRuntimeDirectory=$after" "-p:RpfRuntimeDirectory=$after" || exit 1
operations="$root/validation/IQueryAmbient/Operations/SourceSdk/SourceSdk.csproj"
run operations-after 0 dotnet build "$operations" "${flags[@]}" "-p:CandidateRuntimeDirectory=$after" "-p:RpfRuntimeDirectory=$after" || exit 1
cp -- "$root/validation/IQueryAmbient/Operations/SourceSdk/bin/Release/net10.0/SourceSdk.dll" "$before/RootSdk-Operations.dll" || exit 1
cp -- "$before/RootSdk-Operations.dll" "$after/RootSdk-Operations.dll" || exit 1
host=/tmp/rpf-dispatcher-operation-callback/validation/DispatcherOperationCallback/Observer/bin/Release/net10.0/Observer.dll
for epoch in before after; do
 runtime="$out/$epoch-runtime"
 for actor in Genuine-Operations RootSdk-Operations; do
  run "$epoch-$actor" 0 dotnet "$host" "$runtime/$actor.dll" IQueryAmbientFixture.Probe Run "$out/$epoch-$actor" || exit 1
 done
done
sha256sum -c "$out/root-source-inputs.sha256" > "$out/root-source-after-check.txt" || exit 1
