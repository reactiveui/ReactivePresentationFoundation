#!/usr/bin/env bash
set -euo pipefail
source /workspace/setup/activate.sh
base=/workspace/ReactivePresentationFoundation/artifacts/usable-initialization-current
export TMPDIR="$base/temp" DOTNET_CLI_USE_MSBUILD_SERVER=0 MSBUILDDISABLENODEREUSE=1 DOTNET_GCHeapHardLimit=80000000
cd "$base/mirror"
for pair in 'src/RPF.System.Xaml/RPF.System.Xaml.csproj SX' 'tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj WBTests'; do
 read -r project name <<< "$pair"
 available=$(df -B1 --output=avail "$base" | tail -n 1)
 test "$available" -ge 4194304
 set +e
 dotnet build "$project" -c Release -f net10.0 -m:1 -nr:false -v:normal -warnaserror -p:BuildProjectReferences=false -p:UseSharedCompilation=false -p:CopyLocalLockFileAssemblies=false -p:CopyLocalRuntimeTargetAssets=false -p:CustomAfterMicrosoftCommonTargets="$base/records/NoNative.targets" > "$base/records/$name-build001.txt" 2>&1
 status=$?
 set -e
 printf '%s\n' "$status" > "$base/records/$name-build001.exit"
 tail -n 8 "$base/records/$name-build001.txt"
 test "$status" -eq 0
 size=$(du -s -B1 "$base" | cut -f1)
 test "$size" -le 10485760
done
