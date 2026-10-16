#!/usr/bin/env bash
set -u
source /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
root=/workspace/ReactivePresentationFoundation
worker=/tmp/rpf-api-workers/dependency-object-nonvirtual-implementation
packet="$worker/artifacts/dependency-object-nonvirtual"
before=/tmp/rpf-dependency-object-nonvirtual-root/before-runtime
after=/tmp/rpf-dependency-object-nonvirtual-root/owner-runtime
out="$root/artifacts/dependency-object-nonvirtual-root"
run() {
    local name=$1 expected=$2
    shift 2
    "$@" > "$out/$name.stdout.txt" 2> "$out/$name.stderr.txt"
    local actual=$?
    printf '%s\n' "$actual" > "$out/$name.exit"
    if [ "$actual" -ne "$expected" ]; then printf 'Unexpected exit %s: %s (wanted %s)\n' "$name" "$actual" "$expected"; return 1; fi
}
run fields 0 dotnet "$packet/FieldSnapshot/bin/Release/net10.0/FieldSnapshot.dll" "$before" "$after" || exit 1
run execution 0 dotnet "$packet/ILGuard/bin/Release/net10.0/ILGuard.dll" "$before" "$after" || exit 1
sha256sum -c "$out/owner-runtime-before.sha256" > "$out/owner-runtime-after-check.txt" || exit 1
printf 'Independent nonvirtual field/execution guards pass.\n'
