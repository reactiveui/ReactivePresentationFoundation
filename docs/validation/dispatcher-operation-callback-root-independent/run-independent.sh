#!/usr/bin/env bash
set -u
source /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
root=/workspace/ReactivePresentationFoundation
worker=/tmp/rpf-dispatcher-operation-callback
stage="$worker/artifacts/dispatcher-operation-callback/composed"
out="$root/artifacts/dispatcher-operation-callback-root"
run() {
    local name=$1 expected=$2
    shift 2
    "$@" > "$out/$name.stdout.txt" 2> "$out/$name.stderr.txt"
    local actual=$?
    printf '%s\n' "$actual" > "$out/$name.exit"
    if [ "$actual" -ne "$expected" ]; then printf 'Unexpected exit %s: %s (wanted %s)\n' "$name" "$actual" "$expected"; return 1; fi
}
(cd "$stage/products" && sha256sum -c "$stage/products.sha256") > "$out/products-before-check.txt" || exit 1
find "$worker/validation/DispatcherOperationCallback" -type f \( -name '*.cs' -o -name '*.csproj' -o -name 'Directory.Build.*' \) -not -path '*/bin/*' -not -path '*/obj/*' -print0 | sort -z | xargs -0 sha256sum > "$out/fixture-inputs.sha256"
find "$worker/validation/DispatcherOperationCallback" -path '*/bin/Release/*' -type f \( -name '*.dll' -o -name '*.deps.json' -o -name '*.runtimeconfig.json' \) -print0 | sort -z | xargs -0 sha256sum > "$out/tiny-actors-before.sha256"
for method in Control StandardDelegateControl; do
    run "Before-$method" 0 dotnet "$stage/before-runtime/Observer.dll" "$stage/before-runtime/Genuine.dll" DispatcherOperationCallbackFixture.Caller "$method" "$out/Before-$method" || exit 1
done
run Before-Direct 1 dotnet "$stage/before-runtime/Observer.dll" "$stage/before-runtime/Genuine.dll" DispatcherOperationCallbackFixture.Caller Direct "$out/Before-Direct" || exit 1
for caller in Genuine SourceSdk; do
    for method in Control StandardDelegateControl Direct Queued Abort AsyncDelegateRuntime; do
        run "$caller-$method" 0 dotnet "$stage/runtime/Observer.dll" "$stage/runtime/$caller.dll" DispatcherOperationCallbackFixture.Caller "$method" "$out/$caller-$method" || exit 1
    done
done
run metadata 0 dotnet "$worker/validation/DispatcherOperationCallback/Metadata/bin/Release/net11.0/Metadata.dll" "$stage/products" || exit 1
run comparison 0 dotnet "$worker/validation/DispatcherOperationCallback/Compare/bin/Release/net11.0/Compare.dll" "$out/metadata.stdout.txt" "$stage/TypeForwarders-before.cs" "$worker/src/RPF.WindowsBase.Facade/TypeForwarders.cs" /tmp/rpf-visual-ancestry-root/products/WindowsBase.dll "$stage/products/WindowsBase.dll" || exit 1
run allocation 0 dotnet "$stage/probe-runtime/Measurements.dll" || exit 1
run lifetime 0 dotnet "$stage/probe-runtime/Lifetime.dll" || exit 1
sha256sum -c "$out/tiny-actors-before.sha256" > "$out/tiny-actors-after-check.txt" || exit 1
sha256sum -c "$out/fixture-inputs.sha256" > "$out/fixture-after-check.txt" || exit 1
(cd "$stage/products" && sha256sum -c "$stage/products.sha256") > "$out/products-after-check.txt" || exit 1
printf 'All independent tiny gates passed.\n'
