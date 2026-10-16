#!/bin/bash
set -euo pipefail
base=/dev/shm/rpf-xaml-indexing-reader-admission/final3074
own=/dev/shm/rpf-sort-description-implementation
out=$own/final-current
mkdir -p "$out/products" "$out/runtime"
cp -a "$base/products/." "$out/products/"
for family in RPF.WindowsBase WindowsBase; do
 for ext in dll pdb xml; do cp --remove-destination "$own/candidate001/products/$family.$ext" "$out/products/$family.$ext"; done
done
cp -as "$base/runtime/." "$out/runtime/"
for path in "$out/products/"*; do name=${path##*/}; rm "$out/runtime/$name"; cp "$path" "$out/runtime/$name"; done
for name in RPF.WindowsBase.Tests.dll RPF.WindowsBase.Tests.pdb RPF.WindowsBase.Tests.deps.json RPF.WindowsBase.Tests.runtimeconfig.json; do rm "$out/runtime/$name"; cp "$own/candidate001/test-runtime/$name" "$out/runtime/$name"; done
for path in "$own/candidate001/runtime/"SortDescription.*; do cp "$path" "$out/runtime/"; done
cd "$out"
find products -type f -print0 | sort -z | xargs -0 sha256sum > records/products.sha256
find -L runtime -type f -print0 | sort -z | xargs -0 sha256sum > records/runtime-before.sha256
sha256sum runtime/*Tests.dll runtime/*Tests.pdb runtime/*Tests.deps.json runtime/*Tests.runtimeconfig.json > records/actors.sha256
sha256sum runtime/SortDescription.* > records/callers.sha256
