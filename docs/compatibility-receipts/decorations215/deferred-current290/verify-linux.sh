#!/usr/bin/env bash
set -euo pipefail
source /home/rpf/rpf-env.sh
workspace=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation
repo=/root/rpf-cleanup-validation
receipt="$workspace/docs/compatibility-receipts/decorations215/deferred-current290"
probe=/home/rpf/deferred-current290
logs="$workspace/artifacts/deferred-current290"
mkdir -p "$probe" "$logs"
cp "$workspace/src/RPF.Core/ReactivePropertyStore.cs" "$repo/src/RPF.Core/ReactivePropertyStore.cs"
cp "$workspace"/src/RPF.WindowsBase/DependencyObject*.cs "$repo/src/RPF.WindowsBase/"
cd "$repo"
dotnet build src/RPF.Core/RPF.Core.csproj -c Release -f net10.0 --no-restore -p:BuildProjectReferences=false -m:1 -nr:false > "$logs/linux-core-build.txt" 2>&1
dotnet build src/RPF.WindowsBase/RPF.WindowsBase.csproj -c Release -f net10.0 --no-restore -p:BuildProjectReferences=false -m:1 -nr:false > "$logs/linux-windowsbase-build.txt" 2>&1
cp "$receipt/DeferredCurrentOracle.cs" "$receipt/DeferredCurrentOracle.csproj" "$probe/"
cd "$probe"
dotnet publish DeferredCurrentOracle.csproj -c Release -r linux-x64 -p:PublishAot=true -p:TrimmerSingleWarn=false -p:RepositoryRoot="$repo" -p:FrameworkDllDirectory="$repo/src/RPF.WindowsBase/bin/Release/net10.0" -m:1 -nr:false -o native > "$logs/linux-native-publish.txt" 2>&1
native/RPF.WindowsBase.Tests > "$logs/linux-native.txt" 2>&1
dotnet publish DeferredCurrentOracle.csproj -c Release -r linux-x64 --self-contained false -p:PublishAot=false -p:PublishTrimmed=false -p:RepositoryRoot="$repo" -p:FrameworkDllDirectory="$repo/src/RPF.WindowsBase/bin/Release/net10.0" -m:1 -nr:false -o managed > "$logs/linux-managed-publish.txt" 2>&1
dotnet managed/RPF.WindowsBase.Tests.dll > "$logs/linux-managed.txt" 2>&1
diff -u "$logs/linux-managed.txt" "$logs/linux-native.txt" > "$logs/linux-comparison.txt"
sha256sum native/RPF.WindowsBase.Tests "$repo/src/RPF.WindowsBase/bin/Release/net10.0/WindowsBase.dll" "$repo/src/RPF.Core/bin/Release/net10.0/RPF.Core.dll" DeferredCurrentOracle.cs DeferredCurrentOracle.csproj > "$logs/linux-identities.txt"
printf 'native_exit=0\nmanaged_exit=0\ncomparison_exit=0\n'
