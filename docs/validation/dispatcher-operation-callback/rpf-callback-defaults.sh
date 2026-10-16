#!/usr/bin/env bash
set -euo pipefail
cd /tmp/rpf-dispatcher-operation-callback
. /workspace/setup/activate.sh
export DOTNET_GCHeapHardLimit=30000000 DOTNET_TieredCompilation=0
gate=$PWD/artifacts/dispatcher-operation-callback/$1
frozen=/tmp/rpf-dispatcher-operation-events/artifacts/dispatcher-operation-events/composed/measure-runtime
mkdir "$gate/default-runtime"
for file in "$frozen/"*; do
 name=$(basename "$file")
 case "$name" in RPF.Core.dll|RPF.WindowsBase.dll|WindowsBase.dll|System.Xaml.dll|PresentationCore.dll|PresentationFramework.dll) ;; *) cp -a "$file" "$gate/default-runtime/";; esac
done
cp "$gate/products/"*.dll "$gate/default-runtime/"
(cd "$gate/default-runtime" && sha256sum ./*) > "$gate/default-runtime-before.sha256"
for mode in action typed getter shape; do
 set +e
 case "$mode" in
 action) dotnet "$gate/default-runtime/DispatcherOperations.Measurements.dll" > "$gate/default-$mode.json" 2> "$gate/default-$mode.stderr.txt";;
 typed) dotnet "$gate/default-runtime/DispatcherOperations.Measurements.dll" "$gate/default-runtime/GenuineOperations.dll" measure > "$gate/default-$mode.json" 2> "$gate/default-$mode.stderr.txt";;
 *) dotnet "$gate/default-runtime/Observer.dll" "$mode" > "$gate/default-$mode.json" 2> "$gate/default-$mode.stderr.txt";;
 esac
 status=$?
 set -e
 printf '%s\n' "$status" > "$gate/default-$mode.exit"
 test "$status" -eq 0
done
(cd "$gate/default-runtime" && sha256sum -c "$gate/default-runtime-before.sha256") > "$gate/default-runtime-after.txt"
