#!/usr/bin/env bash
set -u
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
root=/workspace/ReactivePresentationFoundation
out="$root/artifacts/datetime-serializer-root"
runtime="$out/runtime"
before="$root/artifacts/iquery-ambient-root/after-runtime"
run() {
 local label="$1" expected="$2"
 shift 2
 "$@" >"$out/$label.stdout.txt" 2>"$out/$label.stderr.txt"
 local actual=$?
 printf '%s\n' "$actual" >"$out/$label.exit"
 [ "$actual" -eq "$expected" ]
}
project="$root/validation/DateTimeSerialization/SourceSdk/SourceSdk.csproj"
compiler="$root/src/RPF.Xaml.Compiler/bin/Release/net10.0/RPF.Xaml.Compiler.dll"
flags=(-c Release -m:1 -nr:false -v:normal -p:UseSharedCompilation=false -warnaserror "-p:RpfRepositoryRoot=$root" "-p:RPFCompilerPath=$compiler")
run sdk-before 1 dotnet build "$project" "${flags[@]}" "-p:RpfRuntimeDirectory=$before" || exit 1
run sdk-after 0 dotnet build "$project" "${flags[@]}" "-p:RpfRuntimeDirectory=$runtime" || exit 1
cp -- "$root/validation/DateTimeSerialization/SourceSdk/bin/Release/net10.0/DateTimeSerializer.Policy002.dll" "$runtime/RootSdk.Policy002.dll" || exit 1
for zone in UTC America/New_York; do
 case "$zone" in UTC) label=UTC ;; *) label=NY ;; esac
 for actor in DateTimeSerializer.Policy002 RootSdk.Policy002; do
  for method in Control Capabilities Errors RoundTrips Lexicals CultureAndContext Overrides Factory FactoryPrecedence; do
   run "$label-$actor-$method" 0 env "TZ=$zone" dotnet "$runtime/DecoratorRecovery.PortableHost.dll" "$runtime/$actor.dll" DateTimePolicy.Caller "$method" "$out/$label-$actor-$method" || exit 1
  done
 done
done
sha256sum -c "$out/early-source-import.sha256" > "$out/source-after-check.txt" || exit 1
