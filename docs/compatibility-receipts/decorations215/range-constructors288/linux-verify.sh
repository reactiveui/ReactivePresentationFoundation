#!/usr/bin/env bash
set -euo pipefail
source /home/rpf/rpf-env.sh
repo=/root/rpf-cleanup-validation
workspace=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation
receipt="$workspace/docs/compatibility-receipts/decorations215/range-constructors288"
logs="$workspace/artifacts/range-constructors288"
for file in Span.cs Bold.cs Italic.cs Underline.cs Hyperlink.cs TextPointer.RangeWrapping.cs TextElementCollection.RangeWrapping.cs TextElement.RangeWrapping.cs TextSymbolSnapshot.cs; do
  cp "$workspace/src/RPF.PresentationFramework/Documents/$file" "$repo/src/RPF.PresentationFramework/Documents/$file"
done
cd "$repo"
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -c Release -f net10.0 --no-restore -p:BuildProjectReferences=false -m:1 -nr:false > "$logs/linux-product-build.txt" 2>&1
for cohort in range callback atomic; do
  probe="/home/rpf/range-constructors288-$cohort"
  mkdir -p "$probe"
  source_file=WindowsOracle.cs
  if [[ "$cohort" == callback ]]; then source_file=CallbackOracle.cs; fi
  if [[ "$cohort" == atomic ]]; then source_file=AtomicOracle.cs; fi
  cp "$receipt/$source_file" "$probe/WindowsOracle.cs"
  cp "$receipt/RpfOracle.csproj" "$probe/"
  cd "$probe"
  dotnet publish RpfOracle.csproj -c Release -r linux-x64 -p:PublishAot=true -p:FrameworkDllDirectory="$repo/src/RPF.PresentationFramework/bin/Release/net10.0" -m:1 -nr:false -o native > "$logs/linux-native-$cohort-publish.txt" 2>&1
  native/RpfOracle > "$logs/linux-native-$cohort.txt" 2>&1
  printf 'native_%s_exit=0\n' "$cohort"
  sha256sum native/RpfOracle "$repo/src/RPF.PresentationFramework/bin/Release/net10.0/PresentationFramework.dll" WindowsOracle.cs RpfOracle.csproj > "$logs/linux-native-$cohort-identities.txt"
done
