#!/usr/bin/env bash
set -u
cd /dev/shm/rpf-sort-description-implementation/repo
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=0x80000000
flock --close /dev/shm/rpf-compiler-lane-2.lock dotnet build tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj -c Release -f net10.0 -m:1 /nr:false /p:BuildProjectReferences=false /p:UseSharedCompilation=false /p:CopyLocalLockFileAssemblies=false /p:CopyLocalRuntimeTargetAssets=false /p:CustomAfterMicrosoftCommonTargets=/dev/shm/rpf-sort-description-implementation/build001/native-observer.targets /p:NativeObservationPath=/dev/shm/rpf-sort-description-implementation/build001/Test-native003.json /v:normal > /dev/shm/rpf-sort-description-implementation/build001/Test-build003.txt 2>&1
result=$?
printf '%s\n' "$result" > /dev/shm/rpf-sort-description-implementation/build001/Test-build003.exit
exit "$result"
