#!/usr/bin/env bash
set -u
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000 DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1
worker=/tmp/rpf-dependency-object-notification-parameter-implementation
packet="$worker/artifacts/notification-parameter"
out=${1:?Pass a fresh output directory}
mkdir -p "$out"
run() {
  local label="$1"
  shift
  "$@" >"$out/$label.stdout.txt" 2>"$out/$label.stderr.txt"
  local result=$?
  printf '%s\n' "$result" >"$out/$label.exit"
  return "$result"
}
run original-final dotnet "$packet/RuntimeProof/bin/Release/net10.0/RuntimeProof.dll" "$packet/final/products" /workspace/rpf-api-workers/dependency-object-declared-contracts/artifacts/dependency-object-declared-contracts/HookGenuine/bin/Release/net10.0-windows/HookGenuine.dll e || exit $?
run sdk-final dotnet "$packet/RuntimeProof/bin/Release/net10.0/RuntimeProof.dll" "$packet/final/products" "$packet/SourceSdk/bin/Release/net10.0/SourceSdk.dll" e || exit $?
for assembly in RPF.WindowsBase PresentationCore PresentationFramework; do
  run "$assembly-IL" dotnet "$packet/ILProof/bin/Release/net11.0/ILProof.dll" "/tmp/rpf-markup-return-type-post-nonvirtual/products/$assembly.dll" "$packet/final/products/$assembly.dll" "$out/$assembly-IL.json" || exit $?
done
run contract dotnet "$packet/ContractProof/bin/Release/net11.0/ContractProof.dll" /tmp/rpf-markup-return-type-post-nonvirtual/products "$packet/final/products" "$packet/presentation-runtime" || exit $?
run source dotnet "$packet/SourceProof/bin/Release/net11.0/SourceProof.dll" "$packet/source-before" "$worker" "$packet/final/products" "$packet/inputs/old-patch-files.txt" || exit $?
