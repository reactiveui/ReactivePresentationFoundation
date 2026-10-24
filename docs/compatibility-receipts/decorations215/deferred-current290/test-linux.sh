#!/usr/bin/env bash
set -euo pipefail
source /home/rpf/rpf-env.sh
workspace=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation
repo=/root/rpf-cleanup-validation
logs="$workspace/artifacts/deferred-current290"
cp "$workspace/tests/RPF.WindowsBase.Tests/DeferredCurrentValueTests.cs" "$repo/tests/RPF.WindowsBase.Tests/DeferredCurrentValueTests.cs"
cd "$repo"
for tfm in net10.0 net11.0; do
  dotnet build src/RPF.Core/RPF.Core.csproj -c Release -f "$tfm" --no-restore -p:BuildProjectReferences=false -m:1 -nr:false > "$logs/linux-core-build-$tfm.txt" 2>&1
  dotnet build src/RPF.WindowsBase/RPF.WindowsBase.csproj -c Release -f "$tfm" --no-restore -p:BuildProjectReferences=false -m:1 -nr:false > "$logs/linux-windowsbase-build-$tfm.txt" 2>&1
  dotnet build tests/RPF.WindowsBase.Tests/RPF.WindowsBase.Tests.csproj -c Release -f "$tfm" --no-restore -p:BuildProjectReferences=false -m:1 -nr:false > "$logs/linux-test-build-$tfm.txt" 2>&1
  dotnet "tests/RPF.WindowsBase.Tests/bin/Release/$tfm/RPF.WindowsBase.Tests.dll" --progress off --no-ansi > "$logs/linux-test-$tfm.txt" 2>&1
  sha256sum "src/RPF.WindowsBase/bin/Release/$tfm/WindowsBase.dll" "tests/RPF.WindowsBase.Tests/bin/Release/$tfm/WindowsBase.dll" "tests/RPF.WindowsBase.Tests/bin/Release/$tfm/RPF.WindowsBase.Tests.dll" > "$logs/linux-test-identities-$tfm.txt"
  printf '%s_tests_exit=0\n' "$tfm"
done
