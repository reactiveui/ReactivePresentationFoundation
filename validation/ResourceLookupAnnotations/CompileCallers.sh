#!/bin/bash
set -eu
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
cd "$(dirname "$0")/../.."
evidence="$PWD/artifacts/resource-lookup-annotations"
for scope in reference candidate; do
  if [ "$scope" = reference ]; then refroot=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0; else refroot="$PWD/artifacts/resource-lookup-annotations/candidate"; fi
  {
    printf '%s\n' /nostdlib+ /target:library /nullable:enable /warnaserror+ /langversion:latest
    printf '/out:%s/%s-caller.dll\n' "$evidence" "$scope"
    for f in /workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0/*.dll; do
      if [ "${f##*/}" != WindowsBase.dll ]; then printf '/reference:%s\n' "$f"; fi
    done
    for f in "$refroot"/*.dll; do printf '/reference:%s\n' "$f"; done
    printf '%s\n' "$PWD/validation/ResourceLookupAnnotations/Shared/Calls.cs"
  } > "$evidence/$scope.rsp"
  dotnet /workspace/toolchains/dotnet/sdk/10.0.401/Roslyn/bincore/csc.dll "@$evidence/$scope.rsp" > "$evidence/$scope-caller.log" 2>&1
done
