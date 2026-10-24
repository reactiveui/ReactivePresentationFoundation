#!/usr/bin/env bash
set -euo pipefail
source /home/rpf/rpf-env.sh
repo=/root/rpf-cleanup-validation
receipt=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/docs/compatibility-receipts/decorations215/run-anchor287
for file in FlowDocument.Symbols.cs TextPointer.Editing.cs TextElementCollection.EditingMutation.cs; do
  cp "/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation/src/RPF.PresentationFramework/Documents/$file" "$repo/src/RPF.PresentationFramework/Documents/$file"
done
cd "$repo"
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -c Release -f net10.0 --no-restore -p:BuildProjectReferences=false -m:1 -nr:false > "$receipt/linux-product-build.txt" 2>&1
probe=/home/rpf/run-anchor287
mkdir -p "$probe"
cp "$receipt/WindowsOracle.cs" "$receipt/RpfOracle.csproj" "$probe/"
cd "$probe"
dotnet publish RpfOracle.csproj -c Release -r linux-x64 -p:PublishAot=true -p:FrameworkDllDirectory="$repo/src/RPF.PresentationFramework/bin/Release/net10.0" -m:1 -nr:false -o native > "$receipt/linux-native-publish.txt" 2>&1
native/RpfOracle > "$receipt/linux-native-execution.txt" 2>&1
printf '\nEXIT_STATUS=%s\n' "$?" >> "$receipt/linux-native-execution.txt"
sha256sum native/RpfOracle "$repo/src/RPF.PresentationFramework/bin/Release/net10.0/PresentationFramework.dll" WindowsOracle.cs RpfOracle.csproj > "$receipt/linux-native-identities.txt"